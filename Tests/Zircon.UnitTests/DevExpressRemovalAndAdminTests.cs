using Library;
using Library.MirDB;
using Library.Persistence;
using Library.SystemModels;
using MirDB;
using Npgsql;
using ServerAdmin.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Zircon.UnitTests;

[Collection("PostgresTestDb")]
public sealed class DevExpressRemovalAndAdminTests
{
    private const string TestConnStr =
        "Host=127.0.0.1;Port=5432;Database=zircon_test;Username=zircon;Password=zircon_dev_pass";

    private static string FindRepoRoot()
    {
        DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (int i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Zircon Server.sln")))
                return dir.FullName;
        }
        throw new DirectoryNotFoundException("Could not locate Zircon Server.sln root.");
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
    public void LegacyServer_And_DevExpressReferences_AreCompletelyRemoved()
    {
        string repoRoot = FindRepoRoot();
        string forbidden = "Dev" + "Express";

        Assert.False(Directory.Exists(Path.Combine(repoRoot, "Server")), "Legacy WinForms Server directory should be removed.");
        Assert.False(File.Exists(Path.Combine(repoRoot, "Server", "Server.csproj")), "Legacy Server.csproj should not exist.");

        string slnText = File.ReadAllText(Path.Combine(repoRoot, "Zircon Server.sln"));
        Assert.DoesNotContain("Server\\Server.csproj", slnText, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ServerAdmin\\ServerAdmin.csproj", slnText, StringComparison.OrdinalIgnoreCase);

        List<string> matches = new();
        foreach (string file in Directory.EnumerateFiles(repoRoot, "*.*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(repoRoot, file);
            if (rel.StartsWith(".git", StringComparison.OrdinalIgnoreCase) ||
                rel.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase) ||
                rel.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Path.GetFileName(file), "DevExpressRemovalAndAdminTests.cs", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!file.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) &&
                !file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string content = File.ReadAllText(file);
            if (content.Contains(forbidden, StringComparison.OrdinalIgnoreCase))
                matches.Add(rel);
        }

        Assert.Empty(matches);
    }

    [Fact]
    public void MirValueCodec_RoundTrips_AllSupportedValueTypes()
    {
        using Session session = new Session(SessionMode.System, new MemoryStoragePlaceholderBackend());
        session.Initialize(typeof(ItemInfo).Assembly);

        ItemInfo item = session.GetCollection<ItemInfo>().CreateNewObject();
        item.ItemName = "Codec Sword";

        Assert.Equal("#AABBCCDD", MirValueCodec.FormatValue(Color.FromArgb(unchecked((int)0xAABBCCDD)), typeof(Color)));
        Assert.True(MirValueCodec.TryParseValue("#AABBCCDD", typeof(Color), session, out object parsedColor, out _));
        Assert.Equal(Color.FromArgb(unchecked((int)0xAABBCCDD)), (Color)parsedColor);

        Assert.Equal("120,240", MirValueCodec.FormatValue(new Point(120, 240), typeof(Point)));
        Assert.True(MirValueCodec.TryParseValue("120, 240", typeof(Point), session, out object parsedPoint, out _));
        Assert.Equal(new Point(120, 240), (Point)parsedPoint);

        Assert.Equal("32,64", MirValueCodec.FormatValue(new Size(32, 64), typeof(Size)));
        Assert.True(MirValueCodec.TryParseValue("32,64", typeof(Size), session, out object parsedSize, out _));
        Assert.Equal(new Size(32, 64), (Size)parsedSize);

        Stats s = new Stats { [Stat.Health] = 250, [Stat.MaxDC] = 45 };
        string statsJson = MirValueCodec.FormatValue(s, typeof(Stats));
        Assert.True(MirValueCodec.TryParseValue(statsJson, typeof(Stats), session, out object parsedStats, out string statsErr), statsErr);
        Assert.Equal(250, ((Stats)parsedStats)[Stat.Health]);
        Assert.Equal(45, ((Stats)parsedStats)[Stat.MaxDC]);

        Assert.True(MirValueCodec.TryParseValue(item.Index.ToString(), typeof(ItemInfo), session, out object parsedFk, out string fkErr), fkErr);
        Assert.Same(item, parsedFk);

        Assert.True(MirValueCodec.TryParseValue("Armour", typeof(ItemType), session, out object parsedEnum, out string enumErr), enumErr);
        Assert.Equal(ItemType.Armour, (ItemType)parsedEnum);
    }

    [Fact]
    public void ServerConfigService_LoadAndSave_RoundTripsSections()
    {
        string repoRoot = FindRepoRoot();
        string liveIni = Path.GetFullPath(Path.Combine(repoRoot, "..", "Debug", "ServerCore", "Server.ini"));
        Assert.True(File.Exists(liveIni), $"Missing Server.ini at {liveIni}");

        string tempIni = Path.Combine(Path.GetTempPath(), $"zircon_cfg_test_{Guid.NewGuid():N}.ini");
        File.Copy(liveIni, tempIni, overwrite: true);

        try
        {
            ServerConfigService svc = new ServerConfigService(new AdminOptions { ServerIniPath = tempIni });
            IReadOnlyList<ConfigSectionDto> sections = svc.LoadConfig(tempIni);

            ConfigSectionDto dbSec = sections.FirstOrDefault(s => s.Name == "Database");
            Assert.NotNull(dbSec);
            Assert.Contains(dbSec.Entries, e => e.Key == "DatabaseProvider" && e.Value == "PostgreSQL");

            List<ConfigSectionDto> updated = sections.Select(s =>
            {
                if (s.Name != "Rates") return s;
                return new ConfigSectionDto(
                    s.Name,
                    s.Entries.Select(e => e.Key == "ExperienceRate" ? e with { Value = "7" } : e).ToList());
            }).ToList();

            svc.SaveConfig(updated, tempIni);
            IReadOnlyList<ConfigSectionDto> reloaded = svc.LoadConfig(tempIni);
            ConfigEntryDto expEntry = reloaded.First(s => s.Name == "Rates").Entries.First(e => e.Key == "ExperienceRate");
            Assert.Equal("7", expEntry.Value);
        }
        finally
        {
            if (File.Exists(tempIni))
                File.Delete(tempIni);
        }
    }

    [Fact]
    public void MapGridService_ParsesRealBinaryMapFile()
    {
        string repoRoot = FindRepoRoot();
        string mapFile = Path.GetFullPath(Path.Combine(repoRoot, "..", "Debug", "Client", "Map", "0.map"));
        Assert.True(File.Exists(mapFile), $"Missing map file at {mapFile}");

        (int w, int h, byte[] packed, int walkableCount) = MapGridService.ParseWalkableGrid(mapFile);
        Assert.True(w > 0);
        Assert.True(h > 0);
        Assert.True(walkableCount > 0);
        Assert.Equal((w * h + 7) / 8, packed.Length);
    }

    [Fact]
    public async Task AdminDatabaseService_And_MapGridService_EndToEnd_OnTestDatabase()
    {
        ResetTestDatabase();

        string repoRoot = FindRepoRoot();
        string mapDir = Path.GetFullPath(Path.Combine(repoRoot, "..", "Debug", "Client", "Map"));
        string snapshotPath = Path.Combine(Path.GetTempPath(), $"zircon_admin_snap_{Guid.NewGuid():N}.snapshot");

        AdminOptions options = new AdminOptions
        {
            PostgresConnectionString = TestConnStr,
            MapDirectory = mapDir,
            SnapshotOutputPath = snapshotPath,
            ServerCoreHost = "127.0.0.1",
            ServerCorePort = 7000
        };

        using AdminDatabaseService db = new AdminDatabaseService(options);
        MapGridService mapSvc = new MapGridService(db, options);

        try
        {
            // 1. Table inventory (80 system + 35 user = 115)
            IReadOnlyList<TableDescriptor> sysTables = await db.GetTableDescriptorsAsync(includeUsers: false);
            IReadOnlyList<TableDescriptor> allTables = await db.GetTableDescriptorsAsync(includeUsers: true);
            Assert.Equal(80, sysTables.Count);
            Assert.Equal(115, allTables.Count);

            // 2. System CRUD round-trip + reload persistence
            RowViewDto createdItem = await db.CreateSystemRowAsync("ItemInfo", new Dictionary<string, string>
            {
                ["ItemName"] = "Admin Test Blade",
                ["ItemType"] = "Weapon",
                ["StackSize"] = "1"
            });
            Assert.True(createdItem.Index > 0);

            await db.UpdateSystemRowAsync("ItemInfo", createdItem.Index, new Dictionary<string, string>
            {
                ["ItemName"] = "Admin Blade +7",
                ["Price"] = "12345"
            });

            await db.ReloadSessionAsync();
            TablePageResult queried = await db.QueryTableRowsAsync("ItemInfo", "Admin Blade +7");
            Assert.Contains(queried.Rows, r => r.Index == createdItem.Index && r.Values["Price"] == "12345");

            // 3. Localization CRUD
            await db.UpsertLocalizationAsync(new LocalizationRecord("ItemInfo", createdItem.Index, "ItemName", "zh-CN", "测试宝刀+7"));
            LocalizationPageResult locs = await db.GetLocalizationsAsync(locale: "zh-CN", entityType: "ItemInfo", search: "测试宝刀");
            Assert.Single(locs.Records);

            // 4. Snapshot publish & integrity verification
            PublishSnapshotResult pub = await db.PublishSystemSnapshotAsync(snapshotPath, bumpVersion: true);
            Assert.True(pub.Success);
            Assert.True(pub.ByteSize > 100);
            SnapshotMetadata meta = SystemSnapshotCodec.ReadMetadata(snapshotPath);
            Assert.Equal(pub.NewVersion, meta.SystemDatabaseVersion);
            Assert.Equal(80, meta.TableCount);
            Assert.Equal(1, meta.LocalizationCount);

            await db.DeleteLocalizationAsync("ItemInfo", createdItem.Index, "ItemName", "zh-CN");
            await db.DeleteSystemRowAsync("ItemInfo", createdItem.Index);

            // 5. MapRegion point persistence
            RowViewDto mapRow = await db.CreateSystemRowAsync("MapInfo", new Dictionary<string, string>
            {
                ["FileName"] = "0",
                ["Description"] = "Bichon Test"
            });
            RowViewDto regionRow = await db.CreateSystemRowAsync("MapRegion", new Dictionary<string, string>
            {
                ["Map"] = mapRow.Index.ToString(),
                ["Description"] = "Test Edit Zone",
                ["RegionType"] = "Area"
            });

            MapOverlayRegionDto savedRegion = await mapSvc.SaveRegionPointsAsync(
                mapRow.Index,
                regionRow.Index,
                [new MapPointDto(10, 20), new MapPointDto(11, 20)]);
            Assert.Equal(2, savedRegion.PointCount);

            MapOverlayDataDto overlay = await mapSvc.GetMapOverlayAsync(mapRow.Index);
            Assert.True(overlay.MapFileExists);
            Assert.True(overlay.Width > 0);
            Assert.Contains(overlay.Regions, r => r.Index == regionRow.Index && r.PointCount == 2);

            // 6. Orphan scanner: clean before + detects broken FK + clean after delete
            OrphanReportDto cleanReport = await db.RunOrphanDiagnosticsAsync();
            Assert.Equal(115, cleanReport.TotalTablesScanned);
            Assert.Equal(0, cleanReport.TotalBrokenLinks);

            await using (NpgsqlConnection conn = new NpgsqlConnection(TestConnStr))
            {
                await conn.OpenAsync();
                await using NpgsqlCommand insertOrphan = new NpgsqlCommand(@"
INSERT INTO ""system"".""respawn_info"" (""index"", ""monster_index"", ""region_index"", ""event_spawn"", ""delay"", ""count"", ""drop_set"")
VALUES (999999, 888888, NULL, false, 10, 1, 0);", conn);
                await insertOrphan.ExecuteNonQueryAsync();
            }

            OrphanReportDto orphanReport = await db.RunOrphanDiagnosticsAsync();
            Assert.Contains(orphanReport.BrokenLinks, b =>
                b.SourceTable == "system.respawn_info" &&
                b.SourceIndex == 999999 &&
                b.MissingTargetIndex == 888888);

            await using (NpgsqlConnection conn = new NpgsqlConnection(TestConnStr))
            {
                await conn.OpenAsync();
                await using NpgsqlCommand cleanup = new NpgsqlCommand(@"DELETE FROM ""system"".""respawn_info"" WHERE ""index"" = 999999;", conn);
                await cleanup.ExecuteNonQueryAsync();
            }
        }
        finally
        {
            if (File.Exists(snapshotPath))
                File.Delete(snapshotPath);
        }
    }

    private sealed class MemoryStoragePlaceholderBackend : ISessionStorageBackend
    {
        public bool SupportsIncrementalDeltas => false;
        public void Initialize(Session session, IReadOnlyDictionary<Type, ADBCollection> collections) { }
        public bool LoadSystem(Session session, IReadOnlyDictionary<Type, ADBCollection> collections) => false;
        public void LoadUsers(Session session, IReadOnlyDictionary<Type, ADBCollection> collections) { }
        public string ReadSystemVersion(Session session) => "2026.12.06.1";
        public void EnqueueCommit(PersistenceBatch batch, bool waitForCompletion) { }
        public void FlushAndWait() { }
        public void Dispose() { }
    }
}
