using Library.SystemModels;
using MirDB;
using Server.Envir;
using Server.Models;
using System;
using System.Collections.Generic;
using System.Threading;

namespace Server.Runtime
{
    public sealed class WorldHostOptions
    {
        public string WorldId { get; set; } = "default";
        public bool EnableMapShardParallelism { get; set; } = true;
        public int MapShardWorkerCount { get; set; }
        public int AoiChunkSize { get; set; } = 20;
    }

    public sealed class ServerWorldHost : IDisposable
    {
        private long _objectIdSequence;
        private bool _disposed;

        public WorldHostOptions Options { get; }
        public ISystemClock Clock { get; }
        public IServerTelemetry Telemetry { get; }
        public MapShardScheduler MapShards { get; }
        public CrossMapTransferCoordinator Transfers { get; }
        public IMapRegistry Maps { get; }
        public IAccountSessionService Sessions { get; }
        public IEconomyService Economy { get; }
        public IEventScheduler Events { get; }

        public Session DatabaseSession { get; set; }
        public Random Random { get; set; } = new Random();
        public LinkedList<MapObject> Objects { get; } = new LinkedList<MapObject>();
        public List<MapObject> ActiveObjects { get; } = new List<MapObject>();
        public List<SpawnInfo> Spawns { get; } = new List<SpawnInfo>();
        public List<ConquestWar> ConquestWars { get; } = new List<ConquestWar>();
        public List<EventLog> EventLogs { get; } = new List<EventLog>();

        public ServerWorldHost(
            WorldHostOptions options,
            ISystemClock clock,
            IServerTelemetry telemetry,
            MapShardScheduler mapShards,
            CrossMapTransferCoordinator transfers,
            IMapRegistry maps,
            IAccountSessionService sessions,
            IEconomyService economy,
            IEventScheduler events)
        {
            Options = options ?? new WorldHostOptions();
            Clock = clock ?? throw new ArgumentNullException(nameof(clock));
            Telemetry = telemetry ?? throw new ArgumentNullException(nameof(telemetry));
            MapShards = mapShards ?? throw new ArgumentNullException(nameof(mapShards));
            Transfers = transfers ?? throw new ArgumentNullException(nameof(transfers));
            Maps = maps ?? throw new ArgumentNullException(nameof(maps));
            Sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
            Economy = economy ?? throw new ArgumentNullException(nameof(economy));
            Events = events ?? throw new ArgumentNullException(nameof(events));
        }

        public static ServerWorldHost CreateStandalone(Action<WorldHostOptions> configure = null)
        {
            WorldHostOptions opts = new WorldHostOptions();
            configure?.Invoke(opts);

            ISystemClock clock = new SystemClock();
            ServerTelemetry telemetry = new ServerTelemetry(opts.WorldId);
            MapShardScheduler scheduler = new MapShardScheduler(telemetry, clock);
            CrossMapTransferCoordinator transfers = new CrossMapTransferCoordinator(scheduler, telemetry, clock);
            IMapRegistry maps = new MapRegistry(scheduler);
            IAccountSessionService sessions = new AccountSessionService();
            IEconomyService economy = new EconomyService(telemetry);
            IEventScheduler events = new EventScheduler(clock);

            return new ServerWorldHost(opts, clock, telemetry, scheduler, transfers, maps, sessions, economy, events);
        }

        public uint NextObjectID() => (uint)Interlocked.Increment(ref _objectIdSequence);

        public void ResetRuntimeState()
        {
            Maps.Clear();
            Sessions.Clear();
            Events.Clear();
            Objects.Clear();
            ActiveObjects.Clear();
            Spawns.Clear();
            ConquestWars.Clear();
            EventLogs.Clear();
            Interlocked.Exchange(ref _objectIdSequence, 0);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Telemetry.Dispose();
        }
    }
}
