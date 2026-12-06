using Library;
using Library.MirDB;
using Library.Persistence;
using Library.SystemModels;
using MirDB;
using Server.DBModels;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Zircon.Persistence.Postgres;

namespace MirDbToPostgres
{
    internal static class Program
    {
        private static readonly Assembly[] ModelAssemblies =
        [
            typeof(ItemInfo).Assembly,
            typeof(AccountInfo).Assembly
        ];

        static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                PrintUsage();
                return 1;
            }

            string command = args[0].ToLowerInvariant();
            string sourceDir = GetArg(args, "--source-dir");
            string pgConn = GetArg(args, "--pg");
            string snapshotOut = GetArg(args, "--export-snapshot") ?? GetArg(args, "--output");
            bool verify = args.Contains("--verify", StringComparer.OrdinalIgnoreCase);
            bool verifyOnly = args.Contains("--verify-only", StringComparer.OrdinalIgnoreCase);

            if (string.IsNullOrWhiteSpace(pgConn))
            {
                Console.Error.WriteLine("Missing required --pg <connectionString> argument.");
                PrintUsage();
                return 1;
            }

            try
            {
                switch (command)
                {
                    case "migrate":
                        if (string.IsNullOrWhiteSpace(sourceDir))
                        {
                            Console.Error.WriteLine("Missing required --source-dir <path> argument.");
                            return 1;
                        }
                        return RunMigrate(sourceDir, pgConn, snapshotOut, verify);

                    case "verify":
                        if (string.IsNullOrWhiteSpace(sourceDir))
                        {
                            Console.Error.WriteLine("Missing required --source-dir <path> argument.");
                            return 1;
                        }
                        return RunVerify(sourceDir, pgConn);

                    case "export-snapshot":
                        if (string.IsNullOrWhiteSpace(snapshotOut))
                        {
                            Console.Error.WriteLine("Missing required --output <path> argument.");
                            return 1;
                        }
                        return RunExportSnapshot(pgConn, snapshotOut);

                    case "import-localization":
                        if (string.IsNullOrWhiteSpace(sourceDir))
                        {
                            Console.Error.WriteLine("Missing required --source-dir <path> argument.");
                            return 1;
                        }
                        return RunImportLocalization(sourceDir, pgConn, snapshotOut, verifyOnly);

                    default:
                        Console.Error.WriteLine($"Unknown command '{command}'.");
                        PrintUsage();
                        return 1;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[MirDbToPostgres ERROR] {ex}");
                return 1;
            }
        }

        private static int RunMigrate(string sourceDir, string pgConn, string snapshotOut, bool verify)
        {
            using TempMirDbCopy tempCopy = new TempMirDbCopy(sourceDir);
            using Session legacy = new Session(SessionMode.Both, tempCopy.RootDir, tempCopy.BackupDir) { BackUp = false };
            legacy.Initialize(ModelAssemblies);

            using PostgresSessionBackend pgBackend = new PostgresSessionBackend(pgConn);
            using Session pgSession = new Session(SessionMode.Both, pgBackend);
            pgSession.Initialize(ModelAssemblies);

            bool hasSystem = File.Exists(Path.Combine(tempCopy.RootDir, "System.db"));
            bool hasUsers = File.Exists(Path.Combine(tempCopy.RootDir, "Users.db"));

            Console.WriteLine($"Migrating from '{sourceDir}' (System.db={hasSystem}, Users.db={hasUsers}) into PostgreSQL...");
            pgBackend.ReplaceAllData(legacy, includeSystem: hasSystem, includeUsers: hasUsers);
            Console.WriteLine("PostgreSQL bulk import committed.");

            if (!string.IsNullOrWhiteSpace(snapshotOut))
            {
                using PostgresSessionBackend reloadBackend = new PostgresSessionBackend(pgConn);
                using Session reloadSession = new Session(SessionMode.System, reloadBackend);
                reloadSession.Initialize(ModelAssemblies);
                reloadBackend.ExportSystemSnapshot(reloadSession, snapshotOut);
                Console.WriteLine($"Exported System.snapshot -> '{Path.GetFullPath(snapshotOut)}' (Version={reloadSession.SystemDatabaseVersion})");
            }

            if (verify)
            {
                Console.WriteLine("Running 100% parity verification...");
                if (!VerifyParity(legacy, pgConn))
                    return 1;
            }

            return 0;
        }

        private static int RunVerify(string sourceDir, string pgConn)
        {
            using TempMirDbCopy tempCopy = new TempMirDbCopy(sourceDir);
            using Session legacy = new Session(SessionMode.Both, tempCopy.RootDir, tempCopy.BackupDir) { BackUp = false };
            legacy.Initialize(ModelAssemblies);

            return VerifyParity(legacy, pgConn) ? 0 : 1;
        }

        private static int RunImportLocalization(string sourceDir, string pgConn, string snapshotOut, bool verifyOnly)
        {
            string fullDir = Path.GetFullPath(sourceDir);
            if (!Directory.Exists(fullDir))
            {
                Console.Error.WriteLine($"Localization directory '{fullDir}' does not exist.");
                return 1;
            }

            string[] files = Directory.GetFiles(fullDir, "*.json", SearchOption.TopDirectoryOnly)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (files.Length == 0)
            {
                Console.Error.WriteLine($"No .json localization files found in '{fullDir}'.");
                return 1;
            }

            using PostgresSessionBackend pgBackend = new PostgresSessionBackend(pgConn);
            using Session pgSession = new Session(SessionMode.System, pgBackend);
            pgSession.Initialize(ModelAssemblies);

            IReadOnlyDictionary<Type, ADBCollection> collections = pgSession.GetAllCollections();
            Dictionary<string, ADBCollection> byName = collections.Values
                .Where(c => c.IsSystemCollection)
                .ToDictionary(c => c.EntityType.Name, c => c, StringComparer.OrdinalIgnoreCase);

            Dictionary<string, Dictionary<int, DBObject>> rowsByTable = new(byName.Count, StringComparer.OrdinalIgnoreCase);
            foreach ((string name, ADBCollection col) in byName)
                rowsByTable[name] = col.EnumerateObjects().ToDictionary(o => o.Index);

            JsonSerializerOptions jsonOpts = new() { PropertyNameCaseInsensitive = true };
            List<LocalizationRecord> validated = new();
            HashSet<(string EntityType, int EntityIndex, string FieldName, string Locale)> seen = new();
            List<string> errors = new();

            Regex buttonRx = new(@"\[(?<Text>.*?):(?<ID>.+?)\]", RegexOptions.Compiled);
            Regex colourRx = new(@"\{(?<Text>.*?):(?<Colour>.+?)\}", RegexOptions.Compiled);
            Regex valueRx = new(@"\<(?<Text>.*?):(?<Default>.+?)\>", RegexOptions.Compiled);
            Regex placeholderRx = new(@"\{(\d+)(?::[^}]*)?\}", RegexOptions.Compiled);

            foreach (string file in files)
            {
                LocalizationPackDocument doc = JsonSerializer.Deserialize<LocalizationPackDocument>(File.ReadAllText(file), jsonOpts);
                if (doc == null || string.IsNullOrWhiteSpace(doc.Locale) || doc.Entries == null)
                {
                    errors.Add($"{Path.GetFileName(file)}: Invalid JSON localization pack header or missing locale.");
                    continue;
                }

                string normalizedLocale = SystemSnapshotCodec.NormalizeLocale(doc.Locale);
                foreach (LocalizationPackEntry entry in doc.Entries)
                {
                    string fieldName = !string.IsNullOrWhiteSpace(entry.FieldName) ? entry.FieldName : entry.PropertyName;
                    if (string.IsNullOrWhiteSpace(entry.EntityType) || string.IsNullOrWhiteSpace(fieldName))
                    {
                        errors.Add($"{Path.GetFileName(file)}: Entry missing entityType or fieldName.");
                        continue;
                    }

                    if (!byName.TryGetValue(entry.EntityType, out ADBCollection collection) ||
                        !rowsByTable[collection.EntityType.Name].TryGetValue(entry.EntityIndex, out DBObject obj))
                    {
                        errors.Add($"{Path.GetFileName(file)}: Missing {entry.EntityType}[{entry.EntityIndex}].");
                        continue;
                    }

                    PropertyInfo prop = collection.EntityType.GetProperty(fieldName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                    if (prop == null || !prop.CanWrite || prop.PropertyType != typeof(string))
                    {
                        errors.Add($"{Path.GetFileName(file)}: '{collection.EntityType.Name}.{fieldName}' is not a writable string property.");
                        continue;
                    }

                    if (IsForbiddenLocalizationField(collection.EntityType.Name, prop.Name, obj))
                    {
                        errors.Add($"{Path.GetFileName(file)}: '{collection.EntityType.Name}.{prop.Name}'[{entry.EntityIndex}] is forbidden from localization.");
                        continue;
                    }

                    string baseVal = prop.GetValue(obj) as string ?? string.Empty;
                    string locVal = entry.Value ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(baseVal) && string.IsNullOrWhiteSpace(locVal))
                    {
                        errors.Add($"{Path.GetFileName(file)}: Empty translation for {collection.EntityType.Name}[{entry.EntityIndex}].{prop.Name}.");
                        continue;
                    }

                    if (collection.EntityType == typeof(NPCPage) && prop.Name == nameof(NPCPage.Say))
                    {
                        if (!MultisetEqual(ExtractTokens(buttonRx, baseVal, "ID"), ExtractTokens(buttonRx, locVal, "ID")))
                            errors.Add($"{Path.GetFileName(file)}: NPCPage[{entry.EntityIndex}].Say button IDs mismatch.");
                        if (!MultisetEqual(ExtractTokens(colourRx, baseVal, "Colour"), ExtractTokens(colourRx, locVal, "Colour")))
                            errors.Add($"{Path.GetFileName(file)}: NPCPage[{entry.EntityIndex}].Say colour tags mismatch.");
                        if (!MultisetEqual(ExtractTokens(valueRx, baseVal, "Text"), ExtractTokens(valueRx, locVal, "Text")))
                            errors.Add($"{Path.GetFileName(file)}: NPCPage[{entry.EntityIndex}].Say value tags mismatch.");
                    }
                    else
                    {
                        List<string> basePlaceholders = placeholderRx.Matches(baseVal).Select(m => m.Value).OrderBy(x => x, StringComparer.Ordinal).ToList();
                        List<string> locPlaceholders = placeholderRx.Matches(locVal).Select(m => m.Value).OrderBy(x => x, StringComparer.Ordinal).ToList();
                        if (!basePlaceholders.SequenceEqual(locPlaceholders))
                            errors.Add($"{Path.GetFileName(file)}: Format placeholders mismatch for {collection.EntityType.Name}[{entry.EntityIndex}].{prop.Name}.");
                    }

                    var dedupKey = (collection.EntityType.Name, entry.EntityIndex, prop.Name, normalizedLocale);
                    if (!seen.Add(dedupKey))
                    {
                        errors.Add($"{Path.GetFileName(file)}: Duplicate entry ({dedupKey.Item1}, {dedupKey.Item2}, {dedupKey.Item3}, {dedupKey.Item4}).");
                        continue;
                    }

                    validated.Add(new LocalizationRecord(collection.EntityType.Name, entry.EntityIndex, prop.Name, normalizedLocale, locVal));
                }
            }

            if (errors.Count > 0)
            {
                Console.Error.WriteLine($"Localization validation FAILED with {errors.Count} error(s):");
                foreach (string err in errors.Take(40))
                    Console.Error.WriteLine("  - " + err);
                return 1;
            }

            Console.WriteLine($"Validated {validated.Count} localization entries across {files.Length} file(s).");

            if (!verifyOnly)
            {
                pgBackend.UpsertLocalizations(validated);
                Console.WriteLine($"Upserted {validated.Count} entries into PostgreSQL system.localization_entries.");

                if (!string.IsNullOrWhiteSpace(snapshotOut))
                {
                    pgBackend.ExportSystemSnapshot(pgSession, snapshotOut);
                    SnapshotMetadata meta = SystemSnapshotCodec.ReadMetadata(snapshotOut);
                    Console.WriteLine($"Exported System.snapshot -> '{Path.GetFullPath(snapshotOut)}' (Version={meta.SystemDatabaseVersion}, Tables={meta.TableCount}, Localizations={meta.LocalizationCount})");
                }
            }

            return 0;
        }

        private static bool IsForbiddenLocalizationField(string entityType, string fieldName, DBObject obj)
        {
            if (entityType.Equals(nameof(MapInfo), StringComparison.OrdinalIgnoreCase) &&
                fieldName.Equals(nameof(MapInfo.FileName), StringComparison.OrdinalIgnoreCase))
                return true;

            if (entityType.Equals(nameof(NPCPage), StringComparison.OrdinalIgnoreCase) &&
                (fieldName.Equals(nameof(NPCPage.Arguments), StringComparison.OrdinalIgnoreCase) ||
                 fieldName.Equals(nameof(NPCPage.Description), StringComparison.OrdinalIgnoreCase)))
                return true;

            if (entityType.Equals(nameof(NPCAction), StringComparison.OrdinalIgnoreCase) &&
                obj is NPCAction action && action.ActionType != NPCActionType.Message)
                return true;

            return false;
        }

        private static List<string> ExtractTokens(Regex rx, string text, string groupName) =>
            rx.Matches(text ?? string.Empty)
                .Select(m => m.Groups[groupName].Value)
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToList();

        private static bool MultisetEqual(List<string> a, List<string> b) =>
            a.Count == b.Count && a.SequenceEqual(b, StringComparer.Ordinal);

        private sealed class LocalizationPackDocument
        {
            public string Locale { get; set; }
            public List<LocalizationPackEntry> Entries { get; set; }
        }

        private sealed class LocalizationPackEntry
        {
            public string EntityType { get; set; }
            public int EntityIndex { get; set; }
            public string FieldName { get; set; }
            public string PropertyName { get; set; }
            public string Value { get; set; }
        }

        private static int RunExportSnapshot(string pgConn, string outputPath)
        {
            using PostgresSessionBackend pgBackend = new PostgresSessionBackend(pgConn);
            using Session pgSession = new Session(SessionMode.System, pgBackend);
            pgSession.Initialize(ModelAssemblies);

            pgBackend.ExportSystemSnapshot(pgSession, outputPath);
            Console.WriteLine($"Exported System.snapshot -> '{Path.GetFullPath(outputPath)}' (Version={pgSession.SystemDatabaseVersion})");
            return 0;
        }

        private static bool VerifyParity(Session legacy, string pgConn)
        {
            using PostgresSessionBackend verifyBackend = new PostgresSessionBackend(pgConn);
            using Session pgSession = new Session(SessionMode.Both, verifyBackend);
            pgSession.Initialize(ModelAssemblies);

            IReadOnlyDictionary<Type, ADBCollection> srcCols = legacy.GetAllCollections();
            IReadOnlyDictionary<Type, ADBCollection> dstCols = pgSession.GetAllCollections();

            int systemTables = 0, userTables = 0;
            long systemRows = 0, userRows = 0;
            List<string> mismatches = new List<string>();

            foreach (KeyValuePair<Type, ADBCollection> pair in srcCols.OrderBy(p => p.Key.FullName, StringComparer.Ordinal))
            {
                Type entityType = pair.Key;
                ADBCollection src = pair.Value;
                if (!dstCols.TryGetValue(entityType, out ADBCollection dst))
                {
                    mismatches.Add($"Missing table '{entityType.Name}' in PostgreSQL session.");
                    continue;
                }

                if (src.IsSystemCollection)
                {
                    systemTables++;
                    systemRows += src.Count;
                }
                else
                {
                    userTables++;
                    userRows += src.Count;
                }

                if (src.Count != dst.Count)
                {
                    mismatches.Add($"{entityType.Name}: row count mismatch legacy={src.Count} vs pg={dst.Count}");
                    continue;
                }

                if (src.HighWaterIndex != dst.HighWaterIndex)
                {
                    mismatches.Add($"{entityType.Name}: high-water Index mismatch legacy={src.HighWaterIndex} vs pg={dst.HighWaterIndex}");
                }

                Dictionary<int, DBObject> srcById = src.EnumerateObjects().ToDictionary(x => x.Index);
                Dictionary<int, DBObject> dstById = dst.EnumerateObjects().ToDictionary(x => x.Index);

                if (srcById.Count != dstById.Count)
                {
                    mismatches.Add($"{entityType.Name}: unique Index count mismatch.");
                    continue;
                }

                foreach ((int idx, DBObject srcObj) in srcById)
                {
                    if (!dstById.TryGetValue(idx, out DBObject dstObj))
                    {
                        mismatches.Add($"{entityType.Name}: missing Index={idx} in PostgreSQL.");
                        continue;
                    }

                    foreach (DBValue prop in src.EntityMapping.Properties)
                    {
                        if (prop.Property == null) continue;
                        object v1 = prop.Property.GetValue(srcObj);
                        object v2 = prop.Property.GetValue(dstObj);

                        if (!ValuesEqual(prop, v1, v2))
                        {
                            mismatches.Add($"{entityType.Name}[{idx}].{prop.PropertyName} mismatch: '{FormatVal(v1)}' vs '{FormatVal(v2)}'");
                        }
                    }
                }
            }

            Console.WriteLine($"System tables verified: {systemTables} tables, {systemRows} rows, Version={pgSession.SystemDatabaseVersion}");
            Console.WriteLine($"User tables verified:   {userTables} tables, {userRows} rows");

            DBCollection<AccountInfo> accounts = pgSession.GetCollection<AccountInfo>();
            DBCollection<CharacterInfo> chars = pgSession.GetCollection<CharacterInfo>();
            DBCollection<UserItem> items = pgSession.GetCollection<UserItem>();
            DBCollection<UserCurrency> currencies = pgSession.GetCollection<UserCurrency>();

            Console.WriteLine($"Accounts={accounts.Count}, Characters={chars.Count}, UserItems={items.Count}, UserCurrencies={currencies.Count}");
            foreach (AccountInfo acc in accounts.Binding.Take(20))
                Console.WriteLine($"  Account[{acc.Index}]: {acc.EMailAddress} (Chars={acc.Characters.Count})");
            foreach (CharacterInfo ch in chars.Binding.Take(20))
                Console.WriteLine($"  Character[{ch.Index}]: {ch.CharacterName} (Class={ch.Class}, Level={ch.Level}, Account={ch.Account?.EMailAddress})");

            if (mismatches.Count > 0)
            {
                Console.Error.WriteLine($"PARITY FAILED with {mismatches.Count} mismatch(es):");
                foreach (string msg in mismatches.Take(30))
                    Console.Error.WriteLine("  - " + msg);
                return false;
            }

            Console.WriteLine("PARITY PASSED: 100% lossless match across all tables and properties.");
            return true;
        }

        private static bool ValuesEqual(DBValue prop, object v1, object v2)
        {
            if (prop.Property.PropertyType.IsSubclassOf(typeof(DBObject)))
                return (((DBObject)v1)?.Index ?? 0) == (((DBObject)v2)?.Index ?? 0);

            if (v1 is DateTime d1 && v2 is DateTime d2)
                return d1.ToBinary() == d2.ToBinary();

            if (v1 is Color c1 && v2 is Color c2)
                return c1.ToArgb() == c2.ToArgb();

            if (v1 is string || v2 is string)
                return string.Equals((string)v1 ?? string.Empty, (string)v2 ?? string.Empty, StringComparison.Ordinal);

            if (v1 is byte[] b1 || v2 is byte[] b2)
                return ByteArraysEqual((byte[])v1, (byte[])v2);

            if (v1 is int[] i1 || v2 is int[] i2)
                return IntArraysEqual((int[])v1, (int[])v2);

            if (v1 is Point[] p1 || v2 is Point[] p2)
                return PointArraysEqual((Point[])v1, (Point[])v2);

            if (v1 is BitArray bits1 || v2 is BitArray bits2)
                return BitArraysEqual((BitArray)v1, (BitArray)v2);

            if (v1 is Stats s1 || v2 is Stats s2)
                return StatsEqual((Stats)v1, (Stats)v2);

            return Equals(v1, v2);
        }

        private static bool ByteArraysEqual(byte[] a, byte[] b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            return a.AsSpan().SequenceEqual(b);
        }

        private static bool IntArraysEqual(int[] a, int[] b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            return a.AsSpan().SequenceEqual(b);
        }

        private static bool PointArraysEqual(Point[] a, Point[] b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        private static bool BitArraysEqual(BitArray a, BitArray b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;

            byte[] ba = new byte[(int)Math.Ceiling(a.Length / 8d)];
            byte[] bb = new byte[(int)Math.Ceiling(b.Length / 8d)];
            a.CopyTo(ba, 0);
            b.CopyTo(bb, 0);
            return ba.AsSpan().SequenceEqual(bb);
        }

        private static bool StatsEqual(Stats a, Stats b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null || a.Values.Count != b.Values.Count) return false;
            foreach (KeyValuePair<Stat, int> pair in a.Values)
            {
                if (!b.Values.TryGetValue(pair.Key, out int other) || other != pair.Value)
                    return false;
            }
            return true;
        }

        private static string FormatVal(object v) => v == null ? "<null>" : v.ToString();

        private static string GetArg(string[] args, string name)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return null;
        }

        private static void PrintUsage()
        {
            Console.WriteLine("Usage:");
            Console.WriteLine("  MirDbToPostgres migrate --source-dir <dbDir> --pg <connStr> [--export-snapshot <path>] [--verify]");
            Console.WriteLine("  MirDbToPostgres verify  --source-dir <dbDir> --pg <connStr>");
            Console.WriteLine("  MirDbToPostgres export-snapshot --pg <connStr> --output <path>");
            Console.WriteLine("  MirDbToPostgres import-localization --source-dir <dir> --pg <connStr> [--export-snapshot <path>] [--verify-only]");
        }

        private sealed class TempMirDbCopy : IDisposable
        {
            public string RootDir { get; }
            public string BackupDir { get; }

            public TempMirDbCopy(string sourceDir)
            {
                string fullSrc = Path.GetFullPath(sourceDir);
                RootDir = Path.Combine(Path.GetTempPath(), "MirDbToPg-" + Guid.NewGuid().ToString("N")) + Path.DirectorySeparatorChar;
                BackupDir = Path.Combine(RootDir, "Backup") + Path.DirectorySeparatorChar;
                Directory.CreateDirectory(RootDir);

                foreach (string file in new[] { "System.db", "Users.db" })
                {
                    string src = Path.Combine(fullSrc, file);
                    if (File.Exists(src))
                        File.Copy(src, Path.Combine(RootDir, file), overwrite: true);
                }
            }

            public void Dispose()
            {
                try
                {
                    if (Directory.Exists(RootDir))
                        Directory.Delete(RootDir, recursive: true);
                }
                catch
                {
                }
            }
        }
    }
}
