using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;

namespace Server.Runtime
{
    public sealed record MapShardTelemetryDto(
        string MapFileName,
        string MapDescription,
        bool IsInstance,
        int PlayerCount,
        int ObjectCount,
        long CommandsProcessed,
        int PendingCommands,
        double LastTickMs);

    public sealed record TelemetrySnapshotDto(
        DateTime TimestampUtc,
        string WorldId,
        double UptimeSeconds,
        long TicksTotal,
        double TicksPerSecond,
        double TickP50Ms,
        double TickP95Ms,
        double TickP99Ms,
        int ConnectionsActive,
        int PlayersOnline,
        int MapsLoaded,
        int MapShardsActive,
        int ActiveObjects,
        long AoiQueriesTotal,
        long AoiCandidatesScannedTotal,
        long MapCommandsProcessedTotal,
        long CrossMapTransfersTotal,
        long EconomyTransactionsTotal,
        long PacketsReceivedTotal,
        long PacketsSentTotal,
        long BytesReceivedTotal,
        long BytesSentTotal,
        double GcHeapMb,
        double WorkingSetMb,
        int Gen0Collections,
        int Gen1Collections,
        int Gen2Collections,
        IReadOnlyList<MapShardTelemetryDto> TopShards);

    public interface IServerTelemetry : IDisposable
    {
        string WorldId { get; }
        Activity StartActivity(string name, ActivityKind kind = ActivityKind.Internal);
        void RecordTick(double durationMs, int connectionsActive, int playersOnline, int mapsLoaded, int mapShardsActive, int activeObjects, long totalBytesReceived, long totalBytesSent);
        void RecordMapShardTick(string mapFileName, double durationMs);
        void RecordAoiQuery(int candidateCount);
        void IncrementMapCommands(long count = 1);
        void IncrementCrossMapTransfers(long count = 1);
        void IncrementEconomyTransactions(long count = 1);
        void AddPacketsReceived(long count = 1);
        void AddPacketsSent(long count = 1);
        void UpdateShardSnapshotProvider(Func<IReadOnlyList<MapShardTelemetryDto>> provider);
        TelemetrySnapshotDto CaptureSnapshot();
        string FormatPrometheusText();
    }

    public sealed class ServerTelemetry : IServerTelemetry
    {
        public const string MeterName = "Zircon.Server";
        public const string ActivitySourceName = "Zircon.Server";

        private readonly DateTime _startedUtc = DateTime.UtcNow;
        private readonly Meter _meter;
        private readonly ActivitySource _activitySource;

        private readonly Counter<long> _ticksCounter;
        private readonly Counter<long> _packetsRecvCounter;
        private readonly Counter<long> _packetsSentCounter;
        private readonly Counter<long> _bytesRecvCounter;
        private readonly Counter<long> _bytesSentCounter;
        private readonly Counter<long> _mapCommandsCounter;
        private readonly Counter<long> _crossMapTransfersCounter;
        private readonly Counter<long> _aoiQueriesCounter;
        private readonly Counter<long> _aoiCandidatesCounter;
        private readonly Counter<long> _economyTxCounter;
        private readonly Histogram<double> _tickDurationHist;
        private readonly Histogram<double> _shardTickHist;

        private long _ticksTotal;
        private long _packetsReceivedTotal;
        private long _packetsSentTotal;
        private long _bytesReceivedTotal;
        private long _bytesSentTotal;
        private long _mapCommandsTotal;
        private long _crossMapTransfersTotal;
        private long _aoiQueriesTotal;
        private long _aoiCandidatesTotal;
        private long _economyTransactionsTotal;

        private int _connectionsActive;
        private int _playersOnline;
        private int _mapsLoaded;
        private int _mapShardsActive;
        private int _activeObjects;

        private readonly object _sampleLock = new object();
        private readonly double[] _tickSamples = new double[1024];
        private int _sampleIndex;
        private int _sampleCount;
        private double _ticksPerSecond;
        private long _rateWindowTicks;
        private long _rateWindowTimestampTicks = DateTime.UtcNow.Ticks;
        private Func<IReadOnlyList<MapShardTelemetryDto>> _shardProvider;

        public string WorldId { get; }

        public ServerTelemetry(string worldId = "default")
        {
            WorldId = string.IsNullOrWhiteSpace(worldId) ? "default" : worldId.Trim();
            _meter = new Meter(MeterName, "1.0.0");
            _activitySource = new ActivitySource(ActivitySourceName, "1.0.0");

            _ticksCounter = _meter.CreateCounter<long>("zircon.server.ticks_total", "ticks", "Total world simulation ticks executed");
            _packetsRecvCounter = _meter.CreateCounter<long>("zircon.server.packets_received_total", "packets", "Total packets received from connections");
            _packetsSentCounter = _meter.CreateCounter<long>("zircon.server.packets_sent_total", "packets", "Total packets queued for outbound delivery");
            _bytesRecvCounter = _meter.CreateCounter<long>("zircon.server.bytes_received_total", "bytes", "Total network bytes received");
            _bytesSentCounter = _meter.CreateCounter<long>("zircon.server.bytes_sent_total", "bytes", "Total network bytes sent");
            _mapCommandsCounter = _meter.CreateCounter<long>("zircon.server.map_commands_processed_total", "commands", "Total commands drained across MapShard channels");
            _crossMapTransfersCounter = _meter.CreateCounter<long>("zircon.server.cross_map_transfers_total", "transfers", "Total coordinated cross-map transfers completed");
            _aoiQueriesCounter = _meter.CreateCounter<long>("zircon.server.aoi_queries_total", "queries", "Total spatial 9-cell AOI range queries executed");
            _aoiCandidatesCounter = _meter.CreateCounter<long>("zircon.server.aoi_candidates_scanned_total", "objects", "Total candidate objects inspected during AOI queries");
            _economyTxCounter = _meter.CreateCounter<long>("zircon.server.economy_transactions_total", "transactions", "Total serialized economy/trade transactions");

            _tickDurationHist = _meter.CreateHistogram<double>("zircon.server.tick_duration_ms", "ms", "Server main simulation tick duration in milliseconds");
            _shardTickHist = _meter.CreateHistogram<double>("zircon.server.map_shard_tick_ms", "ms", "Per-map shard tick duration in milliseconds");

            _meter.CreateObservableGauge("zircon.server.connections_active", () => Volatile.Read(ref _connectionsActive), "connections", "Active TCP client connections");
            _meter.CreateObservableGauge("zircon.server.players_online", () => Volatile.Read(ref _playersOnline), "players", "Online players in world");
            _meter.CreateObservableGauge("zircon.server.maps_loaded", () => Volatile.Read(ref _mapsLoaded), "maps", "Loaded normal and instance maps");
            _meter.CreateObservableGauge("zircon.server.map_shards_active", () => Volatile.Read(ref _mapShardsActive), "shards", "Active per-map Channel actors");
            _meter.CreateObservableGauge("zircon.server.active_objects", () => Volatile.Read(ref _activeObjects), "objects", "Active world objects");
            _meter.CreateObservableGauge("zircon.server.gc_heap_mb", () => Math.Round(GC.GetTotalMemory(false) / (1024d * 1024d), 2), "MB", "Managed GC heap allocation");
            _meter.CreateObservableGauge("zircon.server.working_set_mb", () => Math.Round(Process.GetCurrentProcess().WorkingSet64 / (1024d * 1024d), 2), "MB", "Process working set memory");
        }

        public Activity StartActivity(string name, ActivityKind kind = ActivityKind.Internal)
        {
            Activity act = _activitySource.StartActivity(name, kind);
            act?.SetTag("zircon.world_id", WorldId);
            return act;
        }

        public void UpdateShardSnapshotProvider(Func<IReadOnlyList<MapShardTelemetryDto>> provider)
        {
            _shardProvider = provider;
        }

        public void RecordTick(
            double durationMs,
            int connectionsActive,
            int playersOnline,
            int mapsLoaded,
            int mapShardsActive,
            int activeObjects,
            long totalBytesReceived,
            long totalBytesSent)
        {
            Interlocked.Increment(ref _ticksTotal);
            _ticksCounter.Add(1);
            _tickDurationHist.Record(durationMs);

            Volatile.Write(ref _connectionsActive, connectionsActive);
            Volatile.Write(ref _playersOnline, playersOnline);
            Volatile.Write(ref _mapsLoaded, mapsLoaded);
            Volatile.Write(ref _mapShardsActive, mapShardsActive);
            Volatile.Write(ref _activeObjects, activeObjects);

            long prevRecv = Interlocked.Exchange(ref _bytesReceivedTotal, totalBytesReceived);
            long prevSent = Interlocked.Exchange(ref _bytesSentTotal, totalBytesSent);
            if (totalBytesReceived > prevRecv) _bytesRecvCounter.Add(totalBytesReceived - prevRecv);
            if (totalBytesSent > prevSent) _bytesSentCounter.Add(totalBytesSent - prevSent);

            lock (_sampleLock)
            {
                _tickSamples[_sampleIndex] = durationMs;
                _sampleIndex = (_sampleIndex + 1) % _tickSamples.Length;
                if (_sampleCount < _tickSamples.Length) _sampleCount++;

                _rateWindowTicks++;
                long nowTicks = DateTime.UtcNow.Ticks;
                double elapsedSec = (nowTicks - _rateWindowTimestampTicks) / (double)TimeSpan.TicksPerSecond;
                if (elapsedSec >= 1.0)
                {
                    _ticksPerSecond = Math.Round(_rateWindowTicks / elapsedSec, 1);
                    _rateWindowTicks = 0;
                    _rateWindowTimestampTicks = nowTicks;
                }
            }
        }

        public void RecordMapShardTick(string mapFileName, double durationMs)
        {
            _shardTickHist.Record(durationMs, new KeyValuePair<string, object>("map.file_name", mapFileName ?? "unknown"));
        }

        public void RecordAoiQuery(int candidateCount)
        {
            Interlocked.Increment(ref _aoiQueriesTotal);
            _aoiQueriesCounter.Add(1);
            if (candidateCount > 0)
            {
                Interlocked.Add(ref _aoiCandidatesTotal, candidateCount);
                _aoiCandidatesCounter.Add(candidateCount);
            }
        }

        public void IncrementMapCommands(long count = 1)
        {
            if (count <= 0) return;
            Interlocked.Add(ref _mapCommandsTotal, count);
            _mapCommandsCounter.Add(count);
        }

        public void IncrementCrossMapTransfers(long count = 1)
        {
            if (count <= 0) return;
            Interlocked.Add(ref _crossMapTransfersTotal, count);
            _crossMapTransfersCounter.Add(count);
        }

        public void IncrementEconomyTransactions(long count = 1)
        {
            if (count <= 0) return;
            Interlocked.Add(ref _economyTransactionsTotal, count);
            _economyTxCounter.Add(count);
        }

        public void AddPacketsReceived(long count = 1)
        {
            if (count <= 0) return;
            Interlocked.Add(ref _packetsReceivedTotal, count);
            _packetsRecvCounter.Add(count);
        }

        public void AddPacketsSent(long count = 1)
        {
            if (count <= 0) return;
            Interlocked.Add(ref _packetsSentTotal, count);
            _packetsSentCounter.Add(count);
        }

        public TelemetrySnapshotDto CaptureSnapshot()
        {
            double p50 = 0, p95 = 0, p99 = 0, tps;
            lock (_sampleLock)
            {
                tps = _ticksPerSecond;
                if (_sampleCount > 0)
                {
                    double[] copy = new double[_sampleCount];
                    Array.Copy(_tickSamples, copy, _sampleCount);
                    Array.Sort(copy);
                    p50 = Math.Round(Percentile(copy, 0.50), 3);
                    p95 = Math.Round(Percentile(copy, 0.95), 3);
                    p99 = Math.Round(Percentile(copy, 0.99), 3);
                }
            }

            IReadOnlyList<MapShardTelemetryDto> shards = (_shardProvider?.Invoke() ?? Array.Empty<MapShardTelemetryDto>())
                .OrderByDescending(s => s.PlayerCount)
                .ThenByDescending(s => s.CommandsProcessed)
                .Take(12)
                .ToList();

            return new TelemetrySnapshotDto(
                TimestampUtc: DateTime.UtcNow,
                WorldId: WorldId,
                UptimeSeconds: Math.Round((DateTime.UtcNow - _startedUtc).TotalSeconds, 1),
                TicksTotal: Interlocked.Read(ref _ticksTotal),
                TicksPerSecond: tps,
                TickP50Ms: p50,
                TickP95Ms: p95,
                TickP99Ms: p99,
                ConnectionsActive: Volatile.Read(ref _connectionsActive),
                PlayersOnline: Volatile.Read(ref _playersOnline),
                MapsLoaded: Volatile.Read(ref _mapsLoaded),
                MapShardsActive: Volatile.Read(ref _mapShardsActive),
                ActiveObjects: Volatile.Read(ref _activeObjects),
                AoiQueriesTotal: Interlocked.Read(ref _aoiQueriesTotal),
                AoiCandidatesScannedTotal: Interlocked.Read(ref _aoiCandidatesTotal),
                MapCommandsProcessedTotal: Interlocked.Read(ref _mapCommandsTotal),
                CrossMapTransfersTotal: Interlocked.Read(ref _crossMapTransfersTotal),
                EconomyTransactionsTotal: Interlocked.Read(ref _economyTransactionsTotal),
                PacketsReceivedTotal: Interlocked.Read(ref _packetsReceivedTotal),
                PacketsSentTotal: Interlocked.Read(ref _packetsSentTotal),
                BytesReceivedTotal: Interlocked.Read(ref _bytesReceivedTotal),
                BytesSentTotal: Interlocked.Read(ref _bytesSentTotal),
                GcHeapMb: Math.Round(GC.GetTotalMemory(false) / (1024d * 1024d), 2),
                WorkingSetMb: Math.Round(Process.GetCurrentProcess().WorkingSet64 / (1024d * 1024d), 2),
                Gen0Collections: GC.CollectionCount(0),
                Gen1Collections: GC.CollectionCount(1),
                Gen2Collections: GC.CollectionCount(2),
                TopShards: shards);
        }

        public string FormatPrometheusText()
        {
            TelemetrySnapshotDto s = CaptureSnapshot();
            StringBuilder sb = new StringBuilder(1536);

            AppendMetric(sb, "zircon_server_ticks_total", "counter", s.TicksTotal);
            AppendMetric(sb, "zircon_server_ticks_per_second", "gauge", s.TicksPerSecond);
            AppendMetric(sb, "zircon_server_tick_duration_p50_ms", "gauge", s.TickP50Ms);
            AppendMetric(sb, "zircon_server_tick_duration_p95_ms", "gauge", s.TickP95Ms);
            AppendMetric(sb, "zircon_server_tick_duration_p99_ms", "gauge", s.TickP99Ms);
            AppendMetric(sb, "zircon_server_connections_active", "gauge", s.ConnectionsActive);
            AppendMetric(sb, "zircon_server_players_online", "gauge", s.PlayersOnline);
            AppendMetric(sb, "zircon_server_maps_loaded", "gauge", s.MapsLoaded);
            AppendMetric(sb, "zircon_server_map_shards_active", "gauge", s.MapShardsActive);
            AppendMetric(sb, "zircon_server_active_objects", "gauge", s.ActiveObjects);
            AppendMetric(sb, "zircon_server_aoi_queries_total", "counter", s.AoiQueriesTotal);
            AppendMetric(sb, "zircon_server_aoi_candidates_scanned_total", "counter", s.AoiCandidatesScannedTotal);
            AppendMetric(sb, "zircon_server_map_commands_processed_total", "counter", s.MapCommandsProcessedTotal);
            AppendMetric(sb, "zircon_server_cross_map_transfers_total", "counter", s.CrossMapTransfersTotal);
            AppendMetric(sb, "zircon_server_economy_transactions_total", "counter", s.EconomyTransactionsTotal);
            AppendMetric(sb, "zircon_server_packets_received_total", "counter", s.PacketsReceivedTotal);
            AppendMetric(sb, "zircon_server_packets_sent_total", "counter", s.PacketsSentTotal);
            AppendMetric(sb, "zircon_server_bytes_received_total", "counter", s.BytesReceivedTotal);
            AppendMetric(sb, "zircon_server_bytes_sent_total", "counter", s.BytesSentTotal);
            AppendMetric(sb, "zircon_server_gc_heap_mb", "gauge", s.GcHeapMb);
            AppendMetric(sb, "zircon_server_working_set_mb", "gauge", s.WorkingSetMb);

            return sb.ToString();
        }

        private static void AppendMetric(StringBuilder sb, string name, string type, double value)
        {
            sb.Append("# TYPE ").Append(name).Append(' ').Append(type).Append('\n');
            sb.Append(name).Append(' ').Append(value.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }

        private static double Percentile(double[] sorted, double p)
        {
            if (sorted.Length == 0) return 0;
            int idx = Math.Clamp((int)Math.Ceiling(p * sorted.Length) - 1, 0, sorted.Length - 1);
            return sorted[idx];
        }

        public void Dispose()
        {
            _meter.Dispose();
            _activitySource.Dispose();
        }
    }
}
