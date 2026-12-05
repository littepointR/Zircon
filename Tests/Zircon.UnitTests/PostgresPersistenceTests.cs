using Library;
using Library.MirDB;
using Library.Persistence;
using Library.SystemModels;
using MirDB;
using Npgsql;
using Server.DBModels;
using Server.Envir;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using Xunit;
using Zircon.Persistence.Postgres;

namespace Zircon.UnitTests
{
    [CollectionDefinition("PostgresTestDb", DisableParallelization = true)]
    public sealed class PostgresTestDbCollection { }

    [Collection("PostgresTestDb")]
    public sealed class PostgresPersistenceTests
    {
        private const string TestConnStr =
            "Host=127.0.0.1;Port=5432;Database=zircon_test;Username=zircon;Password=zircon_dev_pass";

        private static readonly Assembly[] ModelAssemblies =
        [
            typeof(ItemInfo).Assembly,
            typeof(AccountInfo).Assembly
        ];

        internal static void BindSEnvirCollections(Session session)
        {
            foreach (FieldInfo field in typeof(SEnvir).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.FieldType.IsGenericType && field.FieldType.GetGenericTypeDefinition() == typeof(DBCollection<>))
                    field.SetValue(null, session.GetCollection(field.FieldType.GetGenericArguments()[0]));
            }

            SEnvir.Session = session;
            Globals.CurrencyInfoList = SEnvir.CurrencyInfoList;
        }

        private static void ResetTestDatabase()
        {
            using NpgsqlConnection conn = new NpgsqlConnection(TestConnStr);
            conn.Open();
            using NpgsqlCommand cmd = new NpgsqlCommand(@"
DROP SCHEMA IF EXISTS ""system"" CASCADE;
DROP SCHEMA IF EXISTS ""users"" CASCADE;
DROP TABLE IF EXISTS ""public"".""_zircon_schema_metadata"";
", conn);
            cmd.ExecuteNonQuery();
        }

        [Fact]
        public void EnsureSchema_IsIdempotent_AndRegistersAllSystemAndUserTables()
        {
            ResetTestDatabase();

            using (PostgresSessionBackend backend1 = new PostgresSessionBackend(TestConnStr))
            using (Session s1 = new Session(SessionMode.Both, backend1))
            {
                s1.Initialize(ModelAssemblies);
                Assert.True(s1.GetAllCollections().Count >= 115);
            }

            // Re-run EnsureSchema a second time to verify idempotency
            using (PostgresSessionBackend backend2 = new PostgresSessionBackend(TestConnStr))
            using (Session s2 = new Session(SessionMode.Both, backend2))
            {
                s2.Initialize(ModelAssemblies);
            }

            using NpgsqlConnection conn = new NpgsqlConnection(TestConnStr);
            conn.Open();
            using NpgsqlCommand countCmd = new NpgsqlCommand(
                @"SELECT COUNT(*) FROM ""public"".""_zircon_schema_metadata"";", conn);
            long metaCount = (long)countCmd.ExecuteScalar();
            Assert.True(metaCount >= 115, $"Expected at least 115 metadata rows, got {metaCount}");

            using NpgsqlCommand locCmd = new NpgsqlCommand(
                @"SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = 'system' AND table_name = 'localization_entries';",
                conn);
            Assert.Equal(1L, (long)locCmd.ExecuteScalar());
        }

        [Fact]
        public void AllDbValueTypes_CircularLinks_AndWriteBehindFlush_RoundTripLosslessly()
        {
            ResetTestDatabase();

            DateTime dtUtc = new DateTime(2026, 12, 6, 1, 2, 3, DateTimeKind.Utc);
            DateTime dtLocal = new DateTime(2025, 5, 6, 7, 8, 9, DateTimeKind.Local);
            int swordIndex, regionIndex, accountIndex, charIndex, itemIndex, dropIndex, mailIndex;

            using (PostgresSessionBackend backend = new PostgresSessionBackend(TestConnStr))
            using (Session s = new Session(SessionMode.Both, backend))
            {
                s.Initialize(ModelAssemblies);
                BindSEnvirCollections(s);

                DBCollection<MapInfo> maps = s.GetCollection<MapInfo>();
                MapInfo map = maps.CreateNewObject();
                map.FileName = "0";
                map.Description = "Bichon Test";
                map.Light = LightSetting.Night;
                map.Fight = FightSetting.Safe;
                map.MiniMap = 123;

                DBCollection<MapRegion> regions = s.GetCollection<MapRegion>();
                MapRegion region = regions.CreateNewObject();
                region.Map = map;
                region.Description = "Area";
                region.PointRegion = [new Point(10, 20), new Point(30, 40), new Point(55, 66)];
                region.BitRegion = new BitArray([true, false, true, true, false, false, true, false]);
                region.RegionType = RegionType.Spawn;
                regionIndex = region.Index;

                DBCollection<ItemInfo> items = s.GetCollection<ItemInfo>();
                ItemInfo sword = items.CreateNewObject();
                sword.ItemName = "屠龙";
                sword.ItemType = ItemType.Weapon;
                sword.Price = 123456;
                sword.Durability = 65;
                sword.Weight = 12;
                sword.Rarity = Rarity.Superior;
                sword.SellRate = 0.75m;
                swordIndex = sword.Index;

                DBCollection<ItemInfoStat> itemStats = s.GetCollection<ItemInfoStat>();
                ItemInfoStat minDc = itemStats.CreateNewObject();
                minDc.Item = sword;
                minDc.Stat = Stat.MinDC;
                minDc.Amount = 5;
                ItemInfoStat maxDc = itemStats.CreateNewObject();
                maxDc.Item = sword;
                maxDc.Stat = Stat.MaxDC;
                maxDc.Amount = 35;
                ItemInfoStat accStat = itemStats.CreateNewObject();
                accStat.Item = sword;
                accStat.Stat = Stat.Accuracy;
                accStat.Amount = 2;
                sword.StatsChanged();

                DBCollection<AccountInfo> accounts = s.GetCollection<AccountInfo>();
                AccountInfo acc = accounts.CreateNewObject();
                acc.EMailAddress = "pgtest@zircon.local";
                acc.Password = [1, 2, 3, 4, 5, 250, 255];
                acc.CreationDate = dtUtc;
                acc.BirthDate = dtLocal;
                acc.LastLogin = DateTime.MinValue;
                acc.BanExpiry = DateTime.MaxValue;
                acc.Activated = true;
                accountIndex = acc.Index;

                DBCollection<CharacterInfo> chars = s.GetCollection<CharacterInfo>();
                CharacterInfo ch = chars.CreateNewObject();
                ch.CharacterName = "PgHero";
                ch.Account = acc;
                ch.Class = MirClass.Warrior;
                ch.Gender = MirGender.Male;
                ch.ArmourColour = Color.FromArgb(255, 18, 52, 86);
                ch.HairColour = Color.FromArgb(200, 10, 20, 30);
                ch.CurrentLocation = new Point(150, 235);
                ch.Experience = 987654.321m;
                ch.CreationDate = dtUtc;
                ch.LastLogin = dtLocal;
                charIndex = ch.Index;

                // Circular link: Account -> LastCharacter <-> Character.Account
                acc.LastCharacter = ch;

                DBCollection<UserItem> userItems = s.GetCollection<UserItem>();
                UserItem ui = userItems.CreateNewObject();
                ui.Info = sword;
                ui.Character = ch;
                ui.Account = acc;
                ui.Count = 5_000_000_000L;
                ui.Colour = Color.Gold;
                ui.Flags = UserItemFlags.Bound | UserItemFlags.Marriage;
                ui.ExpireTime = TimeSpan.FromHours(12.5);
                itemIndex = ui.Index;

                UserItemStat uiStat = s.GetCollection<UserItemStat>().CreateNewObject();
                uiStat.Item = ui;
                uiStat.Stat = Stat.MaxAC;
                uiStat.Amount = 7;
                ui.StatsChanged();

                DBCollection<UserDrop> drops = s.GetCollection<UserDrop>();
                UserDrop drop = drops.CreateNewObject();
                drop.Account = acc;
                drop.Item = sword;
                drop.DropCount = 42;
                drop.Progress = 99999.125m;
                dropIndex = drop.Index;

                DBCollection<MailInfo> mails = s.GetCollection<MailInfo>();
                MailInfo mail = mails.CreateNewObject();
                mail.Account = acc;
                mail.Sender = "System";
                mail.Date = dtUtc;
                mail.Subject = "Test";
                mail.Message = "Body";
                mail.Opened = true;
                mailIndex = mail.Index;

                DBCollection<AuctionHistoryInfo> histCol = s.GetCollection<AuctionHistoryInfo>();
                AuctionHistoryInfo hist = histCol.CreateNewObject();
                hist.Info = swordIndex;
                hist.Average = [100, 250, 500];
                hist.LastPrice = 500;

                DBCollection<BuffInfo> buffs = s.GetCollection<BuffInfo>();
                BuffInfo customBuff = buffs.CreateNewObject();
                customBuff.Character = ch;
                customBuff.Type = BuffType.MagicShield;
                customBuff.RemainingTime = TimeSpan.FromMinutes(15);
                customBuff.Stats = new Stats { [Stat.MaxDC] = 11, [Stat.MaxAC] = 7 };

                s.Save(true);
                s.FlushAndWait();
            }

            // Reload completely fresh Session from PostgreSQL and assert parity
            using (PostgresSessionBackend backend2 = new PostgresSessionBackend(TestConnStr))
            using (Session s2 = new Session(SessionMode.Both, backend2))
            {
                s2.Initialize(ModelAssemblies);

                MapRegion reg = s2.GetCollection<MapRegion>().Binding.Single(x => x.Index == regionIndex);
                Assert.NotNull(reg.Map);
                Assert.Equal("Bichon Test", reg.Map.Description);
                Assert.Equal(3, reg.PointRegion.Length);
                Assert.Equal(new Point(30, 40), reg.PointRegion[1]);
                Assert.True(reg.BitRegion[0]);
                Assert.False(reg.BitRegion[1]);
                Assert.True(reg.BitRegion[6]);

                ItemInfo sword = s2.GetCollection<ItemInfo>().Binding.Single(x => x.Index == swordIndex);
                Assert.Equal("屠龙", sword.ItemName);
                Assert.Equal(0.75m, sword.SellRate);
                Assert.Equal(35, sword.Stats[Stat.MaxDC]);

                AccountInfo acc = s2.GetCollection<AccountInfo>().Binding.Single(x => x.Index == accountIndex);
                CharacterInfo ch = s2.GetCollection<CharacterInfo>().Binding.Single(x => x.Index == charIndex);
                Assert.Same(ch, acc.LastCharacter);
                Assert.Same(acc, ch.Account);
                Assert.Equal([1, 2, 3, 4, 5, 250, 255], acc.Password);
                Assert.Equal(dtUtc.ToBinary(), acc.CreationDate.ToBinary());
                Assert.Equal(dtLocal.ToBinary(), acc.BirthDate.ToBinary());
                Assert.Equal(DateTime.MinValue.ToBinary(), acc.LastLogin.ToBinary());
                Assert.Equal(DateTime.MaxValue.ToBinary(), acc.BanExpiry.ToBinary());

                Assert.Equal(Color.FromArgb(255, 18, 52, 86).ToArgb(), ch.ArmourColour.ToArgb());
                Assert.Equal(new Point(150, 235), ch.CurrentLocation);
                Assert.Equal(987654.321m, ch.Experience);

                UserItem ui = s2.GetCollection<UserItem>().Binding.Single(x => x.Index == itemIndex);
                Assert.Same(sword, ui.Info);
                Assert.Equal(5_000_000_000L, ui.Count);
                Assert.Equal(7, ui.Stats[Stat.MaxAC]);
                Assert.Equal(TimeSpan.FromHours(12.5), ui.ExpireTime);

                UserDrop drop = s2.GetCollection<UserDrop>().Binding.Single(x => x.Index == dropIndex);
                Assert.Equal(99999.125m, drop.Progress);
                Assert.Equal(42L, drop.DropCount);

                MailInfo mail = s2.GetCollection<MailInfo>().Binding.Single(x => x.Index == mailIndex);
                Assert.Contains(mail, acc.Mail);

                AuctionHistoryInfo hist = s2.GetCollection<AuctionHistoryInfo>().Binding.Single();
                Assert.Equal([100, 250, 500], hist.Average);

                BuffInfo reloadedBuff = s2.GetCollection<BuffInfo>().Binding.Single(x => x.Type == BuffType.MagicShield);
                Assert.Null(reloadedBuff.Account);
                Assert.Same(ch, reloadedBuff.Character);
                Assert.Equal(TimeSpan.FromMinutes(15), reloadedBuff.RemainingTime);
                Assert.Equal(11, reloadedBuff.Stats[Stat.MaxDC]);
                Assert.Equal(7, reloadedBuff.Stats[Stat.MaxAC]);
            }
        }

        [Fact]
        public void WriteBehind_HandlesDeletes_FastDeletes_TemporaryExclusion_AndHighWaterSequences()
        {
            ResetTestDatabase();

            int keepIdx, delIdx, fastDelIdx;
            using (PostgresSessionBackend backend = new PostgresSessionBackend(TestConnStr))
            using (Session s = new Session(SessionMode.Users, backend))
            {
                s.Initialize(ModelAssemblies);
                BindSEnvirCollections(s);
                DBCollection<AccountInfo> accounts = s.GetCollection<AccountInfo>();

                AccountInfo a1 = accounts.CreateNewObject();
                a1.EMailAddress = "keep@zircon.local";
                a1.Password = [1];
                keepIdx = a1.Index;

                AccountInfo a2 = accounts.CreateNewObject();
                a2.EMailAddress = "delete@zircon.local";
                a2.Password = [2];
                delIdx = a2.Index;

                AccountInfo a3 = accounts.CreateNewObject();
                a3.EMailAddress = "fastdelete@zircon.local";
                a3.Password = [3];
                fastDelIdx = a3.Index;

                AccountInfo aTemp = accounts.CreateNewObject();
                aTemp.EMailAddress = "temp@zircon.local";
                aTemp.Password = [4];
                aTemp.IsTemporary = true;

                // Unpersisted create then immediate delete before first flush should not insert or error
                AccountInfo aTransient = accounts.CreateNewObject();
                aTransient.EMailAddress = "transient@zircon.local";
                aTransient.Delete();

                s.FlushUserDeltaAsync();
                s.FlushAndWait();
                Assert.False(s.HasPendingUserChanges());

                // Now delete a2 and FastDelete a3 after persistence
                a1.RealName = "UpdatedName";
                a2.Delete();
                a3.FastDelete();

                Assert.True(s.HasPendingUserChanges());
                s.FlushUserDeltaAsync();
                s.FlushAndWait();
                Assert.False(s.HasPendingUserChanges());
            }

            using (PostgresSessionBackend backend2 = new PostgresSessionBackend(TestConnStr))
            using (Session s2 = new Session(SessionMode.Users, backend2))
            {
                s2.Initialize(ModelAssemblies);
                DBCollection<AccountInfo> accounts = s2.GetCollection<AccountInfo>();

                Assert.Single(accounts.Binding);
                Assert.Equal(keepIdx, accounts.Binding[0].Index);
                Assert.Equal("UpdatedName", accounts.Binding[0].RealName);
                Assert.True(accounts.HighWaterIndex >= 5);

                // Creating another account must advance past previous HighWaterIndex (no PK collision!)
                AccountInfo next = accounts.CreateNewObject();
                next.EMailAddress = "next@zircon.local";
                next.Password = [9];
                Assert.True(next.Index > delIdx && next.Index > fastDelIdx);
                s2.FlushAndWait();
            }
        }

        [Fact]
        public void SystemSnapshotCodec_RoundTrips_RejectsTampering_AndAppliesLocalizations()
        {
            ResetTestDatabase();

            string snapPath = Path.Combine(Path.GetTempPath(), "ZirconSnapTest-" + Guid.NewGuid().ToString("N") + ".snapshot");
            try
            {
                using (PostgresSessionBackend backend = new PostgresSessionBackend(TestConnStr))
                using (Session s = new Session(SessionMode.System, backend))
                {
                    s.Initialize(ModelAssemblies);
                    ItemInfo sword = s.GetCollection<ItemInfo>().CreateNewObject();
                    sword.ItemName = "Dragon Slayer";
                    sword.ItemType = ItemType.Weapon;
                    sword.Weight = 33;

                    CurrencyInfo gold = s.GetCollection<CurrencyInfo>().CreateNewObject();
                    gold.Type = CurrencyType.Gold;
                    gold.DropItem = sword;

                    s.Save(true);
                    s.FlushAndWait();

                    backend.UpsertLocalizations([
                        new LocalizationRecord(nameof(ItemInfo), sword.Index, nameof(ItemInfo.ItemName), "Chinese", "屠龙宝刀"),
                        new LocalizationRecord(nameof(ItemInfo), sword.Index, nameof(ItemInfo.ItemName), "English", "Dragon Slayer EN")
                    ]);

                    backend.ExportSystemSnapshot(s, snapPath);
                }

                SnapshotMetadata meta = SystemSnapshotCodec.ReadMetadata(snapPath);
                Assert.False(string.IsNullOrWhiteSpace(meta.SystemDatabaseVersion));
                Assert.Equal(2, meta.LocalizationCount);

                // Load snapshot in offline session and apply Chinese locale
                using (Session clientSess = new Session(SessionMode.Users, new SnapshotOnlyTestBackend(snapPath, "Chinese")))
                {
                    clientSess.Initialize(ModelAssemblies);
                    Assert.Equal(meta.SystemDatabaseVersion, clientSess.SystemDatabaseVersion);
                    ItemInfo loaded = clientSess.GetCollection<ItemInfo>().Binding.Single();
                    Assert.Equal("屠龙宝刀", loaded.ItemName);
                }

                // Tamper last byte and verify SHA-256 verification throws InvalidDataException
                byte[] bytes = File.ReadAllBytes(snapPath);
                bytes[^1] ^= 0xFF;
                File.WriteAllBytes(snapPath, bytes);
                Assert.Throws<InvalidDataException>(() => SystemSnapshotCodec.ReadMetadata(snapPath));
            }
            finally
            {
                if (File.Exists(snapPath))
                    File.Delete(snapPath);
            }
        }

        private sealed class SnapshotOnlyTestBackend : ISessionStorageBackend
        {
            private readonly string _snapPath;
            private readonly string _locale;
            private IReadOnlyList<LocalizationRecord> _locs = Array.Empty<LocalizationRecord>();

            public SnapshotOnlyTestBackend(string snapPath, string locale)
            {
                _snapPath = snapPath;
                _locale = locale;
            }

            public bool SupportsIncrementalDeltas => false;

            public void Initialize(Session session, IReadOnlyDictionary<Type, ADBCollection> collections) { }

            public bool LoadSystem(Session session, IReadOnlyDictionary<Type, ADBCollection> collections)
            {
                SnapshotLoadResult res = SystemSnapshotCodec.LoadIntoSession(_snapPath, session, collections);
                _locs = res.Localizations;
                SystemSnapshotCodec.ApplyLocalizations(collections, _locs, _locale);
                return true;
            }

            public void LoadUsers(Session session, IReadOnlyDictionary<Type, ADBCollection> collections) { }
            public string ReadSystemVersion(Session session) => session.SystemDatabaseVersion;
            public void EnqueueCommit(PersistenceBatch batch, bool waitForCompletion) { }
            public void FlushAndWait() { }
            public void Dispose() { }
        }
    }
}
