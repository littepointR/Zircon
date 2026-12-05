using Library;
using Library.MirDB;
using Library.Network;
using Library.Persistence;
using Library.SystemModels;
using Microsoft.Extensions.DependencyInjection;
using MirDB;
using Server.DBModels;
using Server.Envir;
using Server.Envir.Translations;
using Server.Models;
using Server.Models.Monsters;
using Server.Runtime;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using S = Library.Network.ServerPackets;

namespace Zircon.UnitTests;

[Collection("PostgresTestDb")]
public sealed class Phase5ArchitectureAndStressTests
{
    private static Session CreateInMemorySession(out ItemInfo sampleItem, out CurrencyInfo goldCurrency, out MonsterInfo bossInfo)
    {
        Session session = new Session(SessionMode.System | SessionMode.Users, new NullStorageBackend());
        session.Initialize(typeof(ItemInfo).Assembly, typeof(AccountInfo).Assembly);
        PostgresPersistenceTests.BindSEnvirCollections(session);
        SEnvir.Random = new Random(20261206);
        SEnvir.Now = DateTime.UtcNow;
        SEnvir.Rankings = new LinkedList<CharacterInfo>();
        SEnvir.TopRankings = new HashSet<CharacterInfo>();

        goldCurrency = session.GetCollection<CurrencyInfo>().CreateNewObject();
        goldCurrency.Name = "Gold";
        goldCurrency.Type = CurrencyType.Gold;

        sampleItem = session.GetCollection<ItemInfo>().CreateNewObject();
        sampleItem.ItemName = "Dragon Slayer";
        sampleItem.ItemType = ItemType.Weapon;
        sampleItem.StackSize = 1;

        bossInfo = session.GetCollection<MonsterInfo>().CreateNewObject();
        bossInfo.MonsterName = "Zuma King";
        bossInfo.IsBoss = true;

        BaseStat warriorBase = session.GetCollection<BaseStat>().CreateNewObject();
        warriorBase.Class = MirClass.Warrior;
        warriorBase.Level = 1;
        warriorBase.Health = 1000;
        warriorBase.Mana = 500;

        return session;
    }

    private static PlayerObject CreateHeadlessPlayer(Session session, string email, string charName)
    {
        AccountInfo account = session.GetCollection<AccountInfo>().CreateNewObject();
        account.EMailAddress = email;
        account.Password = Array.Empty<byte>();
        account.Activated = true;

        CharacterInfo character = session.GetCollection<CharacterInfo>().CreateNewObject();
        character.Account = account;
        character.CharacterName = charName;
        character.Level = 50;
        character.CurrentHP = 1000;
        character.CurrentMP = 500;

        SConnection con = (SConnection)RuntimeHelpers.GetUninitializedObject(typeof(SConnection));
        con.Observers = new List<SConnection>();
        con.SendList = new ConcurrentQueue<Packet>();
        con.Language = new EnglishMessages();
        con.Stage = GameStage.Game;
        con.Connected = true;

        PlayerObject player = new PlayerObject(character, con);
        con.Player = player;
        return player;
    }

    private sealed class TestProbeObject : MapObject
    {
        public override ObjectType Race => ObjectType.Item;
        public override bool Blocking => false;
        public override Packet GetInfoPacket(PlayerObject ob) => new S.ObjectRemove { ObjectID = ObjectID };
        public override Packet GetDataPacket(PlayerObject ob) => new S.ObjectRemove { ObjectID = ObjectID };
    }

    private sealed class TestBossMonster : MonsterObject
    {
        public TestBossMonster(MonsterInfo info)
        {
            MonsterInfo = info;
        }
    }

    private sealed class NullStorageBackend : ISessionStorageBackend
    {
        public bool SupportsIncrementalDeltas => false;
        public void Initialize(Session session, IReadOnlyDictionary<Type, ADBCollection> collections) { }
        public bool LoadSystem(Session session, IReadOnlyDictionary<Type, ADBCollection> collections) => false;
        public void LoadUsers(Session session, IReadOnlyDictionary<Type, ADBCollection> collections) { }
        public string ReadSystemVersion(Session session) => "2026.12.06.5";
        public void EnqueueCommit(PersistenceBatch batch, bool waitForCompletion) { }
        public void FlushAndWait() { }
        public void Dispose() { }
    }

    [Fact]
    public async Task MultipleWorldHosts_RunConcurrentlyViaDI_WithFullIsolation()
    {
        ServiceCollection scA = new ServiceCollection();
        scA.AddZirconWorldHost(o => { o.WorldId = "world-alpha"; o.AoiChunkSize = 20; });

        ServiceCollection scB = new ServiceCollection();
        scB.AddZirconWorldHost(o => { o.WorldId = "world-beta"; o.AoiChunkSize = 24; });

        await using ServiceProvider spA = scA.BuildServiceProvider();
        await using ServiceProvider spB = scB.BuildServiceProvider();

        ServerWorldHost hostA = spA.GetRequiredService<ServerWorldHost>();
        ServerWorldHost hostB = spB.GetRequiredService<ServerWorldHost>();

        Assert.NotSame(hostA, hostB);
        Assert.NotSame(hostA.Maps, hostB.Maps);
        Assert.NotSame(hostA.Sessions, hostB.Sessions);
        Assert.NotSame(hostA.Economy, hostB.Economy);
        Assert.NotSame(hostA.MapShards, hostB.MapShards);
        Assert.Equal("world-alpha", hostA.Telemetry.WorldId);
        Assert.Equal("world-beta", hostB.Telemetry.WorldId);

        using Session defSession = CreateInMemorySession(out _, out _, out _);
        MapInfo infoA = defSession.GetCollection<MapInfo>().CreateNewObject();
        infoA.FileName = "A0";
        infoA.Description = "Alpha City";

        MapInfo infoB = defSession.GetCollection<MapInfo>().CreateNewObject();
        infoB.FileName = "B0";
        infoB.Description = "Beta City";

        Map mapA = hostA.Maps.GetOrCreateMap(infoA, m => m.InitializeEmptyGrid(120, 120, 20));
        Map mapB = hostB.Maps.GetOrCreateMap(infoB, m => m.InitializeEmptyGrid(120, 120, 24));

        Assert.Equal(1, hostA.Maps.LoadedMapCount);
        Assert.Equal(1, hostB.Maps.LoadedMapCount);
        Assert.Null(hostA.Maps.TryGetMap(infoB));
        Assert.Null(hostB.Maps.TryGetMap(infoA));

        int eventCountA = 0, eventCountB = 0;
        hostA.Events.ScheduleRecurring("pulse-a", TimeSpan.FromMilliseconds(10), _ => Interlocked.Increment(ref eventCountA));
        hostB.Events.ScheduleRecurring("pulse-b", TimeSpan.FromMilliseconds(10), _ => Interlocked.Increment(ref eventCountB));

        Task tA = Task.Run(async () =>
        {
            using (SEnvir.UseHostScope(hostA))
            {
                Assert.Same(hostA, SEnvir.CurrentHost);
                for (int i = 0; i < 20; i++)
                {
                    hostA.Events.Tick(DateTime.UtcNow.AddSeconds(i + 1));
                    await hostA.MapShards.TickAllShardsAsync(DateTime.UtcNow, parallel: true);
                }
            }
        });

        Task tB = Task.Run(async () =>
        {
            using (SEnvir.UseHostScope(hostB))
            {
                Assert.Same(hostB, SEnvir.CurrentHost);
                for (int i = 0; i < 20; i++)
                {
                    hostB.Events.Tick(DateTime.UtcNow.AddSeconds(i + 1));
                    await hostB.MapShards.TickAllShardsAsync(DateTime.UtcNow, parallel: true);
                }
            }
        });

        await Task.WhenAll(tA, tB);

        Assert.Equal(20, eventCountA);
        Assert.Equal(20, eventCountB);
        Assert.Equal(1, mapA.SpatialIndex.ChunkSize > 0 ? 1 : 0);
        Assert.Equal(24, mapB.SpatialIndex.ChunkSize);
    }

    [Fact]
    public void MapSpatialIndex_MatchesLinearScanExactly_AndOutperformsAtScale()
    {
        using ServerWorldHost host = ServerWorldHost.CreateStandalone(o => o.WorldId = "aoi-bench");
        using IDisposable scope = SEnvir.UseHostScope(host);

        const int width = 1000;
        const int height = 1000;
        const int viewRange = 18;
        MapSpatialIndex index = new MapSpatialIndex(width, height, chunkSize: 20);
        Random rng = new Random(424242);

        List<TestProbeObject> actors = new List<TestProbeObject>(1200);
        for (int i = 0; i < 1200; i++)
        {
            TestProbeObject ob = new TestProbeObject
            {
                CurrentLocation = new Point(rng.Next(0, width), rng.Next(0, height))
            };
            actors.Add(ob);
            index.Add(ob, ob.CurrentLocation);
        }

        Assert.Equal(1200, index.TotalObjectCount);

        // 200 random moves + exact brute-force equivalence check on every step
        HashSet<MapObject> aoiSet = new HashSet<MapObject>();
        HashSet<MapObject> linearSet = new HashSet<MapObject>();
        for (int step = 0; step < 200; step++)
        {
            TestProbeObject mover = actors[step % actors.Count];
            Point oldLoc = mover.CurrentLocation;
            Point newLoc = new Point(rng.Next(0, width), rng.Next(0, height));
            mover.CurrentLocation = newLoc;
            index.Move(mover, oldLoc, newLoc);

            Point center = actors[rng.Next(actors.Count)].CurrentLocation;
            aoiSet.Clear();
            linearSet.Clear();

            index.ForEachObjectInRange(center, viewRange, ob => aoiSet.Add(ob), host.Telemetry);
            foreach (TestProbeObject candidate in actors)
            {
                if (Functions.InRange(center, candidate.CurrentLocation, viewRange))
                    linearSet.Add(candidate);
            }

            Assert.True(aoiSet.SetEquals(linearSet), $"AOI mismatch at step {step}: aoi={aoiSet.Count}, linear={linearSet.Count}");
        }

        // Benchmark 2,000 AOI queries vs full linear scan over 1,200 objects
        Stopwatch swLinear = Stopwatch.StartNew();
        long linearHits = 0;
        for (int q = 0; q < 2000; q++)
        {
            Point c = actors[q % actors.Count].CurrentLocation;
            for (int i = 0; i < actors.Count; i++)
            {
                if (Functions.InRange(c, actors[i].CurrentLocation, viewRange))
                    linearHits++;
            }
        }
        swLinear.Stop();

        Stopwatch swAoi = Stopwatch.StartNew();
        long aoiHits = 0;
        for (int q = 0; q < 2000; q++)
        {
            Point c = actors[q % actors.Count].CurrentLocation;
            index.ForEachObjectInRange(c, viewRange, _ => aoiHits++, host.Telemetry);
        }
        swAoi.Stop();

        Assert.Equal(linearHits, aoiHits);
        Assert.True(swAoi.Elapsed < swLinear.Elapsed,
            $"Expected 9-cell spatial AOI ({swAoi.Elapsed.TotalMilliseconds:F2} ms) to be faster than linear scan ({swLinear.Elapsed.TotalMilliseconds:F2} ms).");
    }

    [Fact]
    public void MapObject_And_PlayerObject_AoiVisibility_MatchesExpectedRules()
    {
        using ServerWorldHost host = ServerWorldHost.CreateStandalone(o => o.WorldId = "aoi-visibility");
        using IDisposable scope = SEnvir.UseHostScope(host);
        using Session session = CreateInMemorySession(out _, out _, out MonsterInfo bossInfo);

        MapInfo mapInfo = session.GetCollection<MapInfo>().CreateNewObject();
        mapInfo.FileName = "AOI_MAP";
        mapInfo.Description = "AOI Verification";
        Map map = new Map(mapInfo);
        map.InitializeEmptyGrid(300, 300, chunkSize: 20);

        PlayerObject pNear1 = CreateHeadlessPlayer(session, "near1@test", "NearOne");
        PlayerObject pNear2 = CreateHeadlessPlayer(session, "near2@test", "NearTwo");
        PlayerObject pFarTracker = CreateHeadlessPlayer(session, "far@test", "FarTracker");
        PlayerObject pFarRegular = CreateHeadlessPlayer(session, "reg@test", "FarRegular");
        PlayerObject pGroupMate = CreateHeadlessPlayer(session, "grp@test", "FarGroup");

        pNear1.GroupMembers = [pNear1, pGroupMate];
        pGroupMate.GroupMembers = pNear1.GroupMembers;

        List<MapObject> spawned = new();
        try
        {
            Assert.True(pNear1.Spawn(map, new Point(50, 50)));
            Assert.True(pNear2.Spawn(map, new Point(54, 52)));
            Assert.True(pFarTracker.Spawn(map, new Point(260, 260)));
            pFarTracker.Stats[Stat.BossTracker] = 1;
            Assert.True(pFarRegular.Spawn(map, new Point(265, 265)));
            Assert.True(pGroupMate.Spawn(map, new Point(250, 250)));

            TestBossMonster boss = new TestBossMonster(bossInfo);
            Assert.True(boss.Spawn(map, new Point(55, 55)));
            spawned.AddRange([pNear1, pNear2, pFarTracker, pFarRegular, pGroupMate, boss]);

            // Refresh visibility once all spawned
            pNear1.AddAllObjects();
            pFarTracker.AddAllObjects();
            pFarRegular.AddAllObjects();
            pGroupMate.AddAllObjects();

            // Nearby player sees pNear2 and Boss
            Assert.Contains(pNear2, pNear1.VisibleObjects);
            Assert.Contains(boss, pNear1.VisibleObjects);
            Assert.DoesNotContain(pFarRegular, pNear1.VisibleObjects);

            // Far BossTracker player sees Boss data-object despite > 200 tile distance
            Assert.Contains(boss, pFarTracker.VisibleDataObjects);
            Assert.DoesNotContain(boss, pFarRegular.VisibleDataObjects);

            // Far group mate sees pNear1 in DataObjects despite > 200 tile distance
            Assert.Contains(pNear1, pGroupMate.VisibleDataObjects);
            Assert.DoesNotContain(pNear1, pFarRegular.VisibleDataObjects);

            // Moving pNear2 out of MaxViewRange removes visibility cleanly
            pNear2.Teleport(map, new Point(200, 200), leaveEffect: false, enterEffect: false);
            Assert.DoesNotContain(pNear2, pNear1.VisibleObjects);
            Assert.True(host.Telemetry.CaptureSnapshot().AoiQueriesTotal > 0);
        }
        finally
        {
            foreach (MapObject ob in spawned)
            {
                if (ob.Node != null)
                    ob.Despawn();
            }
        }
    }

    [Fact]
    public async Task MapShardScheduler_Stress_ThousandPlayersAcrossSixteenMaps_ZeroRacesAndStableTicks()
    {
        using ServerWorldHost host = ServerWorldHost.CreateStandalone(o => o.WorldId = "shard-stress");
        using IDisposable scope = SEnvir.UseHostScope(host);
        using Session session = CreateInMemorySession(out _, out _, out _);

        const int mapCount = 16;
        const int playersPerMap = 64; // 1,024 players total
        List<Map> maps = new List<Map>(mapCount);

        for (int m = 0; m < mapCount; m++)
        {
            MapInfo info = session.GetCollection<MapInfo>().CreateNewObject();
            info.FileName = $"SHARD_{m}";
            info.Description = $"Shard Map {m}";
            Map map = host.Maps.GetOrCreateMap(info, created => created.InitializeEmptyGrid(200, 200, 20));
            maps.Add(map);
        }

        List<PlayerObject> players = new List<PlayerObject>(mapCount * playersPerMap);
        try
        {
            for (int m = 0; m < mapCount; m++)
            {
                for (int i = 0; i < playersPerMap; i++)
                {
                    PlayerObject p = CreateHeadlessPlayer(session, $"u{m}_{i}@test", $"Bot_{m}_{i}");
                    Point loc = new Point(20 + (i % 16) * 8, 20 + (i / 16) * 8);
                    Assert.True(p.Spawn(maps[m], loc));
                    players.Add(p);
                }
            }

            Assert.Equal(16, host.MapShards.ShardCount);
            Assert.Equal(1024, maps.Sum(m => m.Players.Count));

            // Fan out 10,240 per-map commands across all 16 Channel<MapCommand> actors concurrently
            List<Task> dispatchTasks = new List<Task>();
            for (int m = 0; m < mapCount; m++)
            {
                int mapIdx = m;
                Map target = maps[mapIdx];
                dispatchTasks.Add(Task.Run(() =>
                {
                    for (int k = 0; k < 640; k++)
                    {
                        PlayerObject mover = players[mapIdx * playersPerMap + (k % playersPerMap)];
                        int nx = 20 + ((k * 7) % 140);
                        int ny = 20 + ((k * 11) % 140);
                        host.MapShards.Dispatch(target, new MapActionCommand(
                            host.Clock.UtcNow,
                            map =>
                            {
                                Cell nextCell = map.GetCell(nx, ny);
                                if (nextCell != null)
                                    mover.CurrentCell = nextCell;
                            }));
                    }
                }));
            }
            await Task.WhenAll(dispatchTasks);

            for (int tick = 0; tick < 5; tick++)
                await host.MapShards.TickAllShardsAsync(DateTime.UtcNow, parallel: true, maxDegreeOfParallelism: 8);

            // Execute 256 concurrent cross-map transfers while ticking shards in parallel
            using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            Task tickDriver = Task.Run(async () =>
            {
                while (!cts.IsCancellationRequested)
                {
                    await host.MapShards.TickAllShardsAsync(DateTime.UtcNow, parallel: true, maxDegreeOfParallelism: 8);
                    await Task.Delay(2);
                }
            });

            List<Task<bool>> transferTasks = new List<Task<bool>>(256);
            for (int t = 0; t < 256; t++)
            {
                PlayerObject p = players[t * 4];
                Map destMap = maps[(maps.IndexOf(p.CurrentMap) + 1) % mapCount];
                transferTasks.Add(host.Transfers.TransferAsync(p, destMap, new Point(100, 100), ct: cts.Token));
            }

            bool[] results = await Task.WhenAll(transferTasks);
            await cts.CancelAsync();
            await tickDriver;

            Assert.All(results, r => Assert.True(r));
            Assert.Equal(1024, maps.Sum(m => m.Players.Count));
            Assert.Equal(1024, maps.Sum(m => m.SpatialIndex.TotalPlayerCount));

            TelemetrySnapshotDto snap = host.Telemetry.CaptureSnapshot();
            Assert.True(snap.MapCommandsProcessedTotal >= 10240);
            Assert.Equal(256, snap.CrossMapTransfersTotal);
        }
        finally
        {
            foreach (PlayerObject p in players)
            {
                if (p.Node != null)
                    p.Despawn();
            }
        }
    }

    [Fact]
    public async Task EconomyService_And_CrossMapTransfer_ConcurrentStress_ZeroDuplication()
    {
        using ServerWorldHost host = ServerWorldHost.CreateStandalone(o => o.WorldId = "econ-stress");
        using IDisposable scope = SEnvir.UseHostScope(host);
        using Session session = CreateInMemorySession(out ItemInfo itemDef, out CurrencyInfo goldDef, out _);

        const int accountCount = 32;
        const long initialGoldPerAccount = 10000;
        List<AccountInfo> accounts = new List<AccountInfo>(accountCount);
        List<UserItem> items = new List<UserItem>(accountCount * 2);

        for (int i = 0; i < accountCount; i++)
        {
            AccountInfo acc = session.GetCollection<AccountInfo>().CreateNewObject();
            acc.EMailAddress = $"econ{i}@test";
            acc.Password = Array.Empty<byte>();
            acc.Gold.Amount = initialGoldPerAccount;
            accounts.Add(acc);

            for (int j = 0; j < 2; j++)
            {
                UserItem ui = session.GetCollection<UserItem>().CreateNewObject();
                ui.Info = itemDef;
                ui.Account = acc;
                ui.Count = 1;
                items.Add(ui);
            }
        }

        // Concurrent transfers and atomic swaps across 16 tasks (total 1,000 gold moves + 300 item swaps)
        List<Task> workers = new List<Task>();
        for (int w = 0; w < 16; w++)
        {
            int seed = 700 + w;
            workers.Add(Task.Run(() =>
            {
                Random rng = new Random(seed);
                for (int step = 0; step < 80; step++)
                {
                    AccountInfo a = accounts[rng.Next(accountCount)];
                    AccountInfo b = accounts[rng.Next(accountCount)];
                    if (a == b) continue;

                    host.Economy.TryTransferGold(a, b, rng.Next(1, 50));

                    UserItem itemA = items[rng.Next(items.Count)];
                    UserItem itemB = items[rng.Next(items.Count)];
                    if (itemA.Account != null && itemB.Account != null)
                        host.Economy.TryAtomicItemSwap(itemA, itemA.Account, itemB, itemB.Account);
                }
            }));
        }

        await Task.WhenAll(workers);

        long totalGoldAfter = accounts.Sum(a => a.Gold.Amount);
        Assert.Equal(accountCount * initialGoldPerAccount, totalGoldAfter);
        Assert.All(accounts, a => Assert.True(a.Gold.Amount >= 0));
        Assert.True(host.Economy.VerifyNoDuplicateItemOwnership(items));
        Assert.Equal(items.Count, items.Count(i => i.Account != null));
        Assert.True(host.Telemetry.CaptureSnapshot().EconomyTransactionsTotal > 0);
    }

    [Fact]
    public void ServerTelemetry_EmitsOpenTelemetryMetricsAndTraces_AndFormatsPrometheus()
    {
        using ServerWorldHost host = ServerWorldHost.CreateStandalone(o => o.WorldId = "otel-check");

        long recordedTicks = 0;
        double lastHistogramMs = -1;
        List<string> recordedActivities = new();

        using MeterListener meterListener = new MeterListener();
        meterListener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == ServerTelemetry.MeterName)
                listener.EnableMeasurementEvents(instrument);
        };
        meterListener.SetMeasurementEventCallback<long>((inst, measurement, _, _) =>
        {
            if (inst.Name == "zircon.server.ticks_total")
                Interlocked.Add(ref recordedTicks, measurement);
        });
        meterListener.SetMeasurementEventCallback<double>((inst, measurement, _, _) =>
        {
            if (inst.Name == "zircon.server.tick_duration_ms")
                lastHistogramMs = measurement;
        });
        meterListener.Start();

        using ActivityListener activityListener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == ServerTelemetry.ActivitySourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = act => recordedActivities.Add(act.OperationName)
        };
        ActivitySource.AddActivityListener(activityListener);

        host.Telemetry.RecordTick(2.45, connectionsActive: 3, playersOnline: 2, mapsLoaded: 5, mapShardsActive: 5, activeObjects: 40, totalBytesReceived: 2048, totalBytesSent: 4096);
        host.Telemetry.RecordAoiQuery(12);
        host.Telemetry.IncrementMapCommands(4);
        using (Activity span = host.Telemetry.StartActivity("TestOperation"))
        {
            span?.SetTag("test.ok", true);
        }

        Assert.Equal(1, Interlocked.Read(ref recordedTicks));
        Assert.Equal(2.45, lastHistogramMs);
        Assert.Contains("TestOperation", recordedActivities);

        string prom = host.Telemetry.FormatPrometheusText();
        Assert.Contains("zircon_server_ticks_total 1", prom);
        Assert.Contains("zircon_server_players_online 2", prom);
        Assert.Contains("zircon_server_map_shards_active 5", prom);
        Assert.Contains("zircon_server_aoi_queries_total 1", prom);
    }
}
