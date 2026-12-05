using Server.Models;
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Channels;

namespace Server.Runtime
{
    public sealed class MapShard
    {
        private readonly Channel<MapCommand> _inbox;
        private readonly IServerTelemetry _telemetry;
        private long _commandsProcessed;
        private int _pendingCount;
        private double _lastTickMs;

        public Map Map { get; }
        public long CommandsProcessed => Interlocked.Read(ref _commandsProcessed);
        public int PendingCount => Volatile.Read(ref _pendingCount);
        public double LastTickMs => Volatile.Read(ref _lastTickMs);

        public MapShard(Map map, IServerTelemetry telemetry = null)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            _telemetry = telemetry;
            _inbox = Channel.CreateUnbounded<MapCommand>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false
            });
        }

        public bool Enqueue(MapCommand command)
        {
            ArgumentNullException.ThrowIfNull(command);
            if (!_inbox.Writer.TryWrite(command))
                return false;

            Interlocked.Increment(ref _pendingCount);
            return true;
        }

        public int DrainPendingCommands(DateTime now)
        {
            int drained = 0;
            while (_inbox.Reader.TryRead(out MapCommand cmd))
            {
                Interlocked.Decrement(ref _pendingCount);
                ExecuteCommand(cmd, now);
                drained++;
            }

            if (drained > 0)
            {
                Interlocked.Add(ref _commandsProcessed, drained);
                _telemetry?.IncrementMapCommands(drained);
            }

            return drained;
        }

        public void ProcessTick(DateTime now, long tickNumber)
        {
            Stopwatch sw = Stopwatch.StartNew();
            DrainPendingCommands(now);
            Map.Process();
            sw.Stop();

            double ms = Math.Round(sw.Elapsed.TotalMilliseconds, 3);
            Volatile.Write(ref _lastTickMs, ms);
            _telemetry?.RecordMapShardTick(Map.Info?.FileName ?? "unknown", ms);
        }

        public MapShardTelemetryDto GetSnapshot()
        {
            return new MapShardTelemetryDto(
                MapFileName: Map.Info?.FileName ?? "unknown",
                MapDescription: Map.Info?.Description ?? string.Empty,
                IsInstance: Map.Instance != null,
                PlayerCount: Map.Players.Count,
                ObjectCount: Map.Objects.Count,
                CommandsProcessed: CommandsProcessed,
                PendingCommands: PendingCount,
                LastTickMs: LastTickMs);
        }

        private void ExecuteCommand(MapCommand command, DateTime now)
        {
            switch (command)
            {
                case MapActionCommand actionCmd:
                    try
                    {
                        actionCmd.Execute?.Invoke(Map);
                        actionCmd.Completion?.TrySetResult(true);
                    }
                    catch (Exception ex)
                    {
                        actionCmd.Completion?.TrySetException(ex);
                    }
                    break;

                case CrossMapTransferCommand transferCmd:
                    try
                    {
                        if (transferCmd.Actor == null || transferCmd.TargetMap == null)
                        {
                            transferCmd.Completion?.TrySetResult(false);
                            return;
                        }

                        if (transferCmd.Actor.CurrentMap == transferCmd.TargetMap)
                        {
                            transferCmd.Completion?.TrySetResult(true);
                            return;
                        }

                        bool moved = transferCmd.Actor.Teleport(
                            transferCmd.TargetMap,
                            transferCmd.TargetLocation,
                            transferCmd.LeaveEffect,
                            transferCmd.EnterEffect);

                        transferCmd.Completion?.TrySetResult(moved);
                    }
                    catch (Exception ex)
                    {
                        transferCmd.Completion?.TrySetException(ex);
                    }
                    break;

                case MapBroadcastCommand broadcastCmd:
                    if (broadcastCmd.Packet == null) break;
                    if (broadcastCmd.Origin.HasValue)
                        Map.Broadcast(broadcastCmd.Origin.Value, broadcastCmd.Packet);
                    else
                        Map.Broadcast(broadcastCmd.Packet);
                    break;

                case MapPacketCommand packetCmd:
                    packetCmd.Connection?.Enqueue(packetCmd.Packet);
                    break;

                case MapTickCommand:
                    Map.Process();
                    break;
            }
        }
    }
}
