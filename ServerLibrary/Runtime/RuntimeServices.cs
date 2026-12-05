using Library;
using Library.SystemModels;
using Server.DBModels;
using Server.Envir;
using Server.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Server.Runtime
{
    public interface IMapRegistry
    {
        int LoadedMapCount { get; }
        IReadOnlyDictionary<MapInfo, Map> NormalMaps { get; }
        IReadOnlyDictionary<InstanceInfo, Dictionary<MapInfo, Map>[]> InstanceMaps { get; }
        Map TryGetMap(MapInfo info, InstanceInfo instance = null, byte instanceSequence = 0);
        Map GetOrCreateMap(MapInfo info, Action<Map> onCreated = null);
        void RegisterMap(MapInfo info, Map map);
        void InitializeInstanceSlots(InstanceInfo instance, int slotCount);
        IReadOnlyList<Map> GetAllMapsSnapshot();
        void UnloadInstance(InstanceInfo instance, byte instanceSequence, Action<Map> onMapUnloading = null);
        void Clear();
    }

    public sealed class MapRegistry : IMapRegistry
    {
        private readonly object _lock = new object();
        private readonly Dictionary<MapInfo, Map> _maps = new Dictionary<MapInfo, Map>();
        private readonly Dictionary<InstanceInfo, Dictionary<MapInfo, Map>[]> _instances = new Dictionary<InstanceInfo, Dictionary<MapInfo, Map>[]>();
        private readonly MapShardScheduler _scheduler;

        public MapRegistry(MapShardScheduler scheduler)
        {
            _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
        }

        public int LoadedMapCount
        {
            get
            {
                lock (_lock)
                {
                    int total = _maps.Count;
                    foreach (Dictionary<MapInfo, Map>[] slots in _instances.Values)
                    {
                        for (int i = 0; i < slots.Length; i++)
                        {
                            if (slots[i] != null)
                                total += slots[i].Count;
                        }
                    }
                    return total;
                }
            }
        }

        public IReadOnlyDictionary<MapInfo, Map> NormalMaps => _maps;
        public IReadOnlyDictionary<InstanceInfo, Dictionary<MapInfo, Map>[]> InstanceMaps => _instances;

        public Map TryGetMap(MapInfo info, InstanceInfo instance = null, byte instanceSequence = 0)
        {
            if (info == null) return null;

            lock (_lock)
            {
                if (instance == null)
                    return _maps.TryGetValue(info, out Map map) ? map : null;

                if (!_instances.TryGetValue(instance, out Dictionary<MapInfo, Map>[] slots))
                    return null;
                if (instanceSequence >= slots.Length || slots[instanceSequence] == null)
                    return null;

                return slots[instanceSequence].TryGetValue(info, out Map instMap) ? instMap : null;
            }
        }

        public Map GetOrCreateMap(MapInfo info, Action<Map> onCreated = null)
        {
            if (info == null) return null;

            lock (_lock)
            {
                if (_maps.TryGetValue(info, out Map existing))
                    return existing;

                Map created = new Map(info);
                _maps[info] = created;
                _scheduler.GetOrCreateShard(created);
                onCreated?.Invoke(created);
                return created;
            }
        }

        public void RegisterMap(MapInfo info, Map map)
        {
            ArgumentNullException.ThrowIfNull(info);
            ArgumentNullException.ThrowIfNull(map);

            lock (_lock)
            {
                _maps[info] = map;
                _scheduler.GetOrCreateShard(map);
            }
        }

        public void InitializeInstanceSlots(InstanceInfo instance, int slotCount)
        {
            ArgumentNullException.ThrowIfNull(instance);
            lock (_lock)
            {
                _instances[instance] = new Dictionary<MapInfo, Map>[Math.Max(1, slotCount)];
            }
        }

        public IReadOnlyList<Map> GetAllMapsSnapshot()
        {
            lock (_lock)
            {
                List<Map> list = new List<Map>(_maps.Values);
                foreach (Dictionary<MapInfo, Map>[] slots in _instances.Values)
                {
                    for (int i = 0; i < slots.Length; i++)
                    {
                        if (slots[i] != null)
                            list.AddRange(slots[i].Values);
                    }
                }
                return list;
            }
        }

        public void UnloadInstance(InstanceInfo instance, byte instanceSequence, Action<Map> onMapUnloading = null)
        {
            if (instance == null) return;

            List<Map> unloading = null;
            lock (_lock)
            {
                if (!_instances.TryGetValue(instance, out Dictionary<MapInfo, Map>[] slots))
                    return;
                if (instanceSequence >= slots.Length || slots[instanceSequence] == null)
                    return;

                unloading = new List<Map>(slots[instanceSequence].Values);
                slots[instanceSequence] = null;
            }

            foreach (Map map in unloading)
            {
                onMapUnloading?.Invoke(map);
                _scheduler.RemoveShard(map);
            }
        }

        public void Clear()
        {
            lock (_lock)
            {
                _maps.Clear();
                _instances.Clear();
                _scheduler.Clear();
            }
        }
    }

    public interface IAccountSessionService
    {
        IReadOnlyList<SConnection> Connections { get; }
        IReadOnlyList<PlayerObject> Players { get; }
        ConcurrentQueue<SConnection> NewConnections { get; }
        Dictionary<string, DateTime> IPBlocks { get; }
        Dictionary<string, int> IPCount { get; }
        int OnlinePlayerCount { get; }
        int ActiveConnectionCount { get; }
        void EnqueueConnection(SConnection connection);
        int AdmitPendingConnections();
        void AddPlayer(PlayerObject player);
        void RemovePlayer(PlayerObject player);
        PlayerObject FindPlayerByName(string characterName);
        void Clear();
    }

    public sealed class AccountSessionService : IAccountSessionService
    {
        private readonly List<SConnection> _connections = new List<SConnection>();
        private readonly List<PlayerObject> _players = new List<PlayerObject>();
        private readonly ConcurrentQueue<SConnection> _newConnections = new ConcurrentQueue<SConnection>();
        private readonly Dictionary<string, DateTime> _ipBlocks = new Dictionary<string, DateTime>();
        private readonly Dictionary<string, int> _ipCount = new Dictionary<string, int>();

        public IReadOnlyList<SConnection> Connections => _connections;
        public List<SConnection> MutableConnections => _connections;
        public IReadOnlyList<PlayerObject> Players => _players;
        public List<PlayerObject> MutablePlayers => _players;
        public ConcurrentQueue<SConnection> NewConnections => _newConnections;
        public Dictionary<string, DateTime> IPBlocks => _ipBlocks;
        public Dictionary<string, int> IPCount => _ipCount;

        public int OnlinePlayerCount => _players.Count;
        public int ActiveConnectionCount => _connections.Count;

        public void EnqueueConnection(SConnection connection)
        {
            if (connection == null) return;
            _newConnections.Enqueue(connection);
        }

        public int AdmitPendingConnections()
        {
            int admitted = 0;
            while (_newConnections.TryDequeue(out SConnection conn))
            {
                _ipCount.TryGetValue(conn.IPAddress ?? string.Empty, out int count);
                _ipCount[conn.IPAddress ?? string.Empty] = count + 1;
                _connections.Add(conn);
                admitted++;
            }
            return admitted;
        }

        public void AddPlayer(PlayerObject player)
        {
            if (player != null && !_players.Contains(player))
                _players.Add(player);
        }

        public void RemovePlayer(PlayerObject player)
        {
            if (player != null)
                _players.Remove(player);
        }

        public PlayerObject FindPlayerByName(string characterName)
        {
            if (string.IsNullOrWhiteSpace(characterName)) return null;
            foreach (PlayerObject p in _players)
            {
                if (string.Equals(p.Name, characterName, StringComparison.OrdinalIgnoreCase))
                    return p;
            }
            return null;
        }

        public void Clear()
        {
            while (_newConnections.TryDequeue(out _)) { }
            _connections.Clear();
            _players.Clear();
            _ipBlocks.Clear();
            _ipCount.Clear();
        }
    }

    public interface IEconomyService
    {
        bool TryTransferGold(AccountInfo from, AccountInfo to, long amount);
        bool TryTransferCurrency(AccountInfo from, AccountInfo to, CurrencyType currencyType, long amount);
        bool TryAtomicItemSwap(UserItem itemA, AccountInfo ownerA, UserItem itemB, AccountInfo ownerB);
        bool VerifyNoDuplicateItemOwnership(IEnumerable<UserItem> items);
    }

    public sealed class EconomyService : IEconomyService
    {
        private readonly object _txLock = new object();
        private readonly IServerTelemetry _telemetry;

        public EconomyService(IServerTelemetry telemetry)
        {
            _telemetry = telemetry ?? throw new ArgumentNullException(nameof(telemetry));
        }

        public bool TryTransferGold(AccountInfo from, AccountInfo to, long amount)
            => TryTransferCurrency(from, to, CurrencyType.Gold, amount);

        public bool TryTransferCurrency(AccountInfo from, AccountInfo to, CurrencyType currencyType, long amount)
        {
            if (from == null || to == null || from == to || amount <= 0)
                return false;

            using Activity span = _telemetry.StartActivity("Economy.TransferCurrency");
            span?.SetTag("currency.type", currencyType.ToString());
            span?.SetTag("amount", amount);

            lock (_txLock)
            {
                UserCurrency src = from.Currencies?.FirstOrDefault(c => c.Info?.Type == currencyType);
                UserCurrency dst = to.Currencies?.FirstOrDefault(c => c.Info?.Type == currencyType);
                if (src == null || dst == null || src.Amount < amount)
                    return false;

                checked
                {
                    long nextDst = dst.Amount + amount;
                    src.Amount -= amount;
                    dst.Amount = nextDst;
                }

                _telemetry.IncrementEconomyTransactions();
                return true;
            }
        }

        public bool TryAtomicItemSwap(UserItem itemA, AccountInfo ownerA, UserItem itemB, AccountInfo ownerB)
        {
            if (itemA == null || itemB == null || ownerA == null || ownerB == null)
                return false;
            if (ReferenceEquals(itemA, itemB) || ReferenceEquals(ownerA, ownerB))
                return false;

            using Activity span = _telemetry.StartActivity("Economy.AtomicItemSwap");

            lock (_txLock)
            {
                if (!IsOwnedByAccount(itemA, ownerA) || !IsOwnedByAccount(itemB, ownerB))
                    return false;

                ClearNonAccountOwners(itemA);
                ClearNonAccountOwners(itemB);

                itemA.Account = ownerB;
                itemB.Account = ownerA;

                _telemetry.IncrementEconomyTransactions();
                return true;
            }
        }

        public bool VerifyNoDuplicateItemOwnership(IEnumerable<UserItem> items)
        {
            if (items == null) return true;

            lock (_txLock)
            {
                HashSet<UserItem> seen = new HashSet<UserItem>();
                foreach (UserItem item in items)
                {
                    if (item == null) continue;
                    if (!seen.Add(item))
                        return false;

                    int ownerSlots = 0;
                    if (item.Account != null) ownerSlots++;
                    if (item.Character != null) ownerSlots++;
                    if (item.Guild != null) ownerSlots++;
                    if (item.Mail != null) ownerSlots++;
                    if (item.Auction != null) ownerSlots++;
                    if (item.Companion != null) ownerSlots++;
                    if (ownerSlots > 1)
                        return false;
                }

                return true;
            }
        }

        private static bool IsOwnedByAccount(UserItem item, AccountInfo account)
        {
            if (item.Account == account) return true;
            if (item.Character != null && item.Character.Account == account) return true;
            return false;
        }

        private static void ClearNonAccountOwners(UserItem item)
        {
            item.Character = null;
            item.Guild = null;
            item.Companion = null;
            item.Auction = null;
            item.Mail = null;
        }
    }

    public interface IEventScheduler
    {
        int JobCount { get; }
        void ScheduleRecurring(string name, TimeSpan interval, Action<DateTime> callback);
        void Tick(DateTime now);
        void Clear();
    }

    public sealed class EventScheduler : IEventScheduler
    {
        private sealed class ScheduledJob
        {
            public string Name;
            public TimeSpan Interval;
            public DateTime NextRunUtc;
            public Action<DateTime> Callback;
        }

        private readonly object _lock = new object();
        private readonly List<ScheduledJob> _jobs = new List<ScheduledJob>();
        private readonly ISystemClock _clock;

        public EventScheduler(ISystemClock clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public int JobCount
        {
            get
            {
                lock (_lock)
                    return _jobs.Count;
            }
        }

        public void ScheduleRecurring(string name, TimeSpan interval, Action<DateTime> callback)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(callback);
            TimeSpan safeInterval = interval <= TimeSpan.Zero ? TimeSpan.FromSeconds(1) : interval;

            lock (_lock)
            {
                _jobs.Add(new ScheduledJob
                {
                    Name = name,
                    Interval = safeInterval,
                    NextRunUtc = _clock.UtcNow + safeInterval,
                    Callback = callback
                });
            }
        }

        public void Tick(DateTime now)
        {
            List<ScheduledJob> due = null;
            lock (_lock)
            {
                for (int i = 0; i < _jobs.Count; i++)
                {
                    ScheduledJob job = _jobs[i];
                    if (now < job.NextRunUtc) continue;
                    job.NextRunUtc = now + job.Interval;
                    due ??= new List<ScheduledJob>();
                    due.Add(job);
                }
            }

            if (due == null) return;
            for (int i = 0; i < due.Count; i++)
                due[i].Callback(now);
        }

        public void Clear()
        {
            lock (_lock)
                _jobs.Clear();
        }
    }
}
