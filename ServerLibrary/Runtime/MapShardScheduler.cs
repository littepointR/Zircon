using Server.Envir;
using Server.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Server.Runtime
{
    public sealed class MapShardScheduler
    {
        private readonly ConcurrentDictionary<Map, MapShard> _shards = new ConcurrentDictionary<Map, MapShard>();
        private readonly IServerTelemetry _telemetry;
        private readonly ISystemClock _clock;
        private long _tickCounter;

        public int ShardCount => _shards.Count;

        public MapShardScheduler(IServerTelemetry telemetry, ISystemClock clock)
        {
            _telemetry = telemetry ?? throw new ArgumentNullException(nameof(telemetry));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _telemetry.UpdateShardSnapshotProvider(GetShardTelemetrySnapshots);
        }

        public MapShard GetOrCreateShard(Map map)
        {
            ArgumentNullException.ThrowIfNull(map);
            return _shards.GetOrAdd(map, m => new MapShard(m, _telemetry));
        }

        public bool TryGetShard(Map map, out MapShard shard)
        {
            if (map == null)
            {
                shard = null;
                return false;
            }
            return _shards.TryGetValue(map, out shard);
        }

        public bool RemoveShard(Map map)
        {
            if (map == null) return false;
            return _shards.TryRemove(map, out _);
        }

        public bool Dispatch(Map map, MapCommand command)
        {
            if (map == null || command == null) return false;
            MapShard shard = GetOrCreateShard(map);
            return shard.Enqueue(command);
        }

        public bool HasAnyPendingCommands()
        {
            foreach (MapShard shard in _shards.Values)
            {
                if (shard.PendingCount > 0)
                    return true;
            }
            return false;
        }

        public int DrainAllPendingCommands(DateTime now)
        {
            int drained = 0;
            foreach (MapShard shard in _shards.Values)
            {
                if (shard.PendingCount > 0)
                    drained += shard.DrainPendingCommands(now);
            }
            return drained;
        }

        public async Task TickAllShardsAsync(DateTime now, bool parallel = true, int maxDegreeOfParallelism = 0, CancellationToken ct = default)
        {
            if (_shards.IsEmpty) return;

            long tickNum = Interlocked.Increment(ref _tickCounter);
            List<MapShard> snapshot = _shards.Values.ToList();

            if (!parallel || snapshot.Count <= 1)
            {
                foreach (MapShard shard in snapshot)
                {
                    ct.ThrowIfCancellationRequested();
                    shard.ProcessTick(now, tickNum);
                }
                return;
            }

            ServerWorldHost callerHost = SEnvir.CurrentHost;
            int workers = maxDegreeOfParallelism > 0
                ? maxDegreeOfParallelism
                : Math.Clamp(Environment.ProcessorCount, 2, 16);

            await Parallel.ForEachAsync(
                snapshot,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = workers,
                    CancellationToken = ct
                },
                (shard, token) =>
                {
                    using (SEnvir.UseHostScope(callerHost))
                    {
                        shard.ProcessTick(now, tickNum);
                    }
                    return ValueTask.CompletedTask;
                }).ConfigureAwait(false);
        }

        public IReadOnlyList<MapShardTelemetryDto> GetShardTelemetrySnapshots()
        {
            if (_shards.IsEmpty)
                return Array.Empty<MapShardTelemetryDto>();

            List<MapShardTelemetryDto> list = new List<MapShardTelemetryDto>(_shards.Count);
            foreach (MapShard shard in _shards.Values)
                list.Add(shard.GetSnapshot());
            return list;
        }

        public void Clear() => _shards.Clear();
    }

    public sealed class CrossMapTransferCoordinator
    {
        private readonly ConcurrentDictionary<uint, byte> _inFlightActorIds = new ConcurrentDictionary<uint, byte>();
        private readonly MapShardScheduler _scheduler;
        private readonly IServerTelemetry _telemetry;
        private readonly ISystemClock _clock;

        public CrossMapTransferCoordinator(
            MapShardScheduler scheduler,
            IServerTelemetry telemetry,
            ISystemClock clock)
        {
            _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
            _telemetry = telemetry ?? throw new ArgumentNullException(nameof(telemetry));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public int InFlightCount => _inFlightActorIds.Count;

        public bool IsTransferring(MapObject actor)
            => actor != null && _inFlightActorIds.ContainsKey(actor.ObjectID);

        public async Task<bool> TransferAsync(
            MapObject actor,
            Map targetMap,
            Point targetLocation,
            bool leaveEffect = false,
            bool enterEffect = false,
            CancellationToken ct = default)
        {
            if (actor == null || targetMap == null)
                return false;

            if (!_inFlightActorIds.TryAdd(actor.ObjectID, 0))
                return false;

            using Activity span = _telemetry.StartActivity("CrossMapTransfer");
            span?.SetTag("actor.id", actor.ObjectID);
            span?.SetTag("target.map", targetMap.Info?.FileName ?? "unknown");

            try
            {
                Map sourceMap = actor.CurrentMap;

                // Phase 1: Detach safely inside source map shard if on another map
                if (sourceMap != null && sourceMap != targetMap)
                {
                    TaskCompletionSource<bool> detachTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
                    _scheduler.Dispatch(sourceMap, new MapActionCommand(
                        _clock.UtcNow,
                        _ =>
                        {
                            actor.CurrentCell = null;
                            actor.CurrentMap = null;
                            actor.RemoveAllObjects();
                        },
                        detachTcs));

                    await detachTcs.Task.WaitAsync(ct).ConfigureAwait(false);
                }

                // Phase 2: Attach cleanly inside destination map shard
                TaskCompletionSource<bool> attachTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
                _scheduler.Dispatch(targetMap, new MapActionCommand(
                    _clock.UtcNow,
                    destMap =>
                    {
                        Cell cell = destMap.GetCell(targetLocation);
                        if (cell == null)
                        {
                            attachTcs.TrySetResult(false);
                            return;
                        }

                        actor.CurrentCell = cell;
                        if (actor.CurrentMap == null)
                            actor.CurrentMap = destMap;

                        actor.AddAllObjects();
                        attachTcs.TrySetResult(true);
                    },
                    attachTcs));

                bool attached = await attachTcs.Task.WaitAsync(ct).ConfigureAwait(false);
                if (attached)
                    _telemetry.IncrementCrossMapTransfers();

                return attached;
            }
            finally
            {
                _inFlightActorIds.TryRemove(actor.ObjectID, out _);
            }
        }
    }
}
