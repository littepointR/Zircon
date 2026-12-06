using Library.MirDB;
using Library.SystemModels;
using MirDB;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

namespace Library.Persistence
{
    public sealed record SnapshotMetadata(string SystemDatabaseVersion, int TableCount, int LocalizationCount, byte[] PayloadSha256);

    public sealed record SnapshotLoadResult(string SystemDatabaseVersion, IReadOnlyList<LocalizationRecord> Localizations);

    public static class SystemSnapshotCodec
    {
        private static readonly byte[] Magic = "ZSNP"u8.ToArray();
        private const int CurrentFormatVersion = 1;
        private static readonly ConditionalWeakTable<ADBCollection, Dictionary<(int Index, string FieldName), string>> BaseLocalizationCache = new();

        public static string NormalizeLocale(string locale)
        {
            if (string.IsNullOrWhiteSpace(locale))
                return string.Empty;

            string trimmed = locale.Trim();
            switch (trimmed.ToUpperInvariant())
            {
                case "CHINESE":
                case "ZH":
                case "ZH-CN":
                case "ZH_CN":
                case "ZH-HANS":
                case "ZH_HANS":
                case "简体中文":
                    return "zh-CN";

                case "ENGLISH":
                case "EN":
                case "EN-US":
                case "EN_US":
                    return "en-US";

                default:
                    return trimmed;
            }
        }

        public static bool IsChineseLocale(string locale) =>
            string.Equals(NormalizeLocale(locale), "zh-CN", StringComparison.OrdinalIgnoreCase);

        public static void Export(Session session, IReadOnlyList<LocalizationRecord> localizations, string outputPath)
        {
            ArgumentNullException.ThrowIfNull(session);
            ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);

            IReadOnlyDictionary<Type, ADBCollection> collections = session.GetAllCollections();
            List<ADBCollection> systemCollections = collections.Values
                .Where(c => c.IsSystemCollection)
                .OrderBy(c => c.EntityType.FullName, StringComparer.Ordinal)
                .ToList();

            string version = session.GetCollection<SystemDatabaseInfo>()?.Binding
                .FirstOrDefault(x => x.Name == Session.SystemDatabaseInfoName)?.Version
                ?? session.SystemDatabaseVersion
                ?? string.Empty;

            byte[] payloadBytes;
            using (MemoryStream payloadStream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(payloadStream, Encoding.UTF8, leaveOpen: true))
            {
                writer.Write(systemCollections.Count);
                foreach (ADBCollection collection in systemCollections)
                {
                    collection.EntityMapping.Save(writer);
                    TableDelta full = collection.CaptureDelta(fullSnapshot: true, resetDirtyState: false);
                    writer.Write(full.NextIndex);
                    writer.Write(full.Upserts.Count);

                    foreach (RowSnapshot row in full.Upserts)
                    {
                        writer.Write(row.Index);
                        for (int i = 0; i < collection.EntityMapping.Properties.Count; i++)
                            collection.EntityMapping.Properties[i].WriteValue(row.Values[i], writer);
                    }
                }

                IReadOnlyList<LocalizationRecord> locs = localizations ?? Array.Empty<LocalizationRecord>();
                writer.Write(locs.Count);
                foreach (LocalizationRecord rec in locs)
                {
                    writer.Write(rec.EntityType ?? string.Empty);
                    writer.Write(rec.EntityIndex);
                    writer.Write(rec.FieldName ?? string.Empty);
                    writer.Write(rec.Locale ?? string.Empty);
                    writer.Write(rec.Value ?? string.Empty);
                }

                writer.Flush();
                payloadBytes = payloadStream.ToArray();
            }

            byte[] sha256 = SHA256.HashData(payloadBytes);
            byte[] compressedBytes;
            using (MemoryStream compressedStream = new MemoryStream())
            {
                using (GZipStream gzip = new GZipStream(compressedStream, CompressionLevel.SmallestSize, leaveOpen: true))
                    gzip.Write(payloadBytes, 0, payloadBytes.Length);
                compressedBytes = compressedStream.ToArray();
            }

            string fullPath = Path.GetFullPath(outputPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string tempPath = fullPath + ".TMP";
            using (FileStream fs = File.Create(tempPath))
            using (BinaryWriter headerWriter = new BinaryWriter(fs, Encoding.UTF8))
            {
                headerWriter.Write(Magic);
                headerWriter.Write(CurrentFormatVersion);
                headerWriter.Write(version);
                headerWriter.Write(sha256);
                headerWriter.Write(compressedBytes.Length);
                headerWriter.Write(compressedBytes);
            }

            File.Move(tempPath, fullPath, overwrite: true);
        }

        public static SnapshotMetadata ReadMetadata(string path)
        {
            (string version, byte[] sha256, byte[] payload) = ReadAndVerifyPayload(path);
            using MemoryStream ms = new MemoryStream(payload);
            using BinaryReader reader = new BinaryReader(ms, Encoding.UTF8);

            int tableCount = reader.ReadInt32();
            for (int t = 0; t < tableCount; t++)
            {
                DBMapping mapping = new DBMapping(Array.Empty<Assembly>(), reader);
                _ = reader.ReadInt32(); // highWaterIndex
                int rowCount = reader.ReadInt32();
                for (int r = 0; r < rowCount; r++)
                {
                    _ = reader.ReadInt32();
                    for (int p = 0; p < mapping.Properties.Count; p++)
                        _ = mapping.Properties[p].ReadValue(reader);
                }
            }

            int localizationCount = reader.ReadInt32();
            return new SnapshotMetadata(version, tableCount, localizationCount, sha256);
        }

        public static SnapshotLoadResult LoadIntoSession(
            string path,
            Session session,
            IReadOnlyDictionary<Type, ADBCollection> collections)
        {
            ArgumentNullException.ThrowIfNull(session);
            ArgumentNullException.ThrowIfNull(collections);

            (string version, _, byte[] payload) = ReadAndVerifyPayload(path);
            using MemoryStream ms = new MemoryStream(payload);
            using BinaryReader reader = new BinaryReader(ms, Encoding.UTF8);

            int tableCount = reader.ReadInt32();
            for (int t = 0; t < tableCount; t++)
            {
                DBMapping mapping = new DBMapping(session.Assemblies, reader);
                int highWaterIndex = reader.ReadInt32();
                int rowCount = reader.ReadInt32();

                List<(int Index, object[] Values)> rows = new List<(int, object[])>(rowCount);
                for (int r = 0; r < rowCount; r++)
                {
                    int rowIndex = reader.ReadInt32();
                    object[] vals = new object[mapping.Properties.Count];
                    for (int p = 0; p < mapping.Properties.Count; p++)
                        vals[p] = mapping.Properties[p].ReadValue(reader);
                    rows.Add((rowIndex, vals));
                }

                if (mapping.Type != null && collections.TryGetValue(mapping.Type, out ADBCollection collection) && collection.IsSystemCollection)
                {
                    if (mapping.Properties.Count == collection.EntityMapping.Properties.Count && mapping.IsMatch(collection.EntityMapping))
                    {
                        collection.LoadFromRows(highWaterIndex, rows, session);
                    }
                    else
                    {
                        List<(int Index, object[] Values)> remapped = RemapRows(rows, mapping, collection.EntityMapping);
                        collection.LoadFromRows(highWaterIndex, remapped, session);
                    }
                }
            }

            int locCount = reader.ReadInt32();
            List<LocalizationRecord> localizations = new List<LocalizationRecord>(locCount);
            for (int i = 0; i < locCount; i++)
            {
                localizations.Add(new LocalizationRecord(
                    reader.ReadString(),
                    reader.ReadInt32(),
                    reader.ReadString(),
                    reader.ReadString(),
                    reader.ReadString()));
            }

            return new SnapshotLoadResult(version, localizations);
        }

        public static int ApplyLocalizations(
            IReadOnlyDictionary<Type, ADBCollection> collections,
            IReadOnlyList<LocalizationRecord> localizations,
            string locale)
        {
            if (collections == null)
                return 0;

            string normalizedLocale = NormalizeLocale(locale);
            Dictionary<string, ADBCollection> byName = collections.Values
                .Where(c => c.IsSystemCollection)
                .ToDictionary(c => c.EntityType.Name, c => c, StringComparer.OrdinalIgnoreCase);

            // Index objects per system collection for O(1) lookup during restore and apply.
            Dictionary<ADBCollection, Dictionary<int, DBObject>> objectMaps = new(byName.Count);
            Dictionary<ADBCollection, Dictionary<string, PropertyInfo>> propMaps = new(byName.Count);

            foreach (ADBCollection collection in byName.Values)
            {
                Dictionary<int, DBObject> objByIndex = new();
                foreach (DBObject obj in collection.EnumerateObjects())
                    objByIndex[obj.Index] = obj;
                objectMaps[collection] = objByIndex;
                propMaps[collection] = new Dictionary<string, PropertyInfo>(StringComparer.Ordinal);

                // Restore any previously overridden properties back to their original base values first.
                if (BaseLocalizationCache.TryGetValue(collection, out Dictionary<(int Index, string FieldName), string> origMap))
                {
                    foreach (KeyValuePair<(int Index, string FieldName), string> prev in origMap)
                    {
                        if (!objByIndex.TryGetValue(prev.Key.Index, out DBObject obj)) continue;
                        PropertyInfo prop = ResolveWritableStringProperty(collection.EntityType, propMaps[collection], prev.Key.FieldName);
                        prop?.SetValue(obj, prev.Value);
                    }
                }
            }

            if (localizations == null || localizations.Count == 0 || string.IsNullOrEmpty(normalizedLocale))
                return 0;

            int applied = 0;
            foreach (LocalizationRecord rec in localizations)
            {
                if (!string.Equals(NormalizeLocale(rec.Locale), normalizedLocale, StringComparison.OrdinalIgnoreCase)) continue;
                if (!byName.TryGetValue(rec.EntityType, out ADBCollection collection)) continue;
                if (!objectMaps[collection].TryGetValue(rec.EntityIndex, out DBObject obj)) continue;

                PropertyInfo prop = ResolveWritableStringProperty(collection.EntityType, propMaps[collection], rec.FieldName);
                if (prop == null) continue;

                Dictionary<(int Index, string FieldName), string> origMap = BaseLocalizationCache.GetOrCreateValue(collection);
                (int EntityIndex, string Name) cacheKey = (rec.EntityIndex, prop.Name);
                if (!origMap.ContainsKey(cacheKey))
                    origMap[cacheKey] = prop.GetValue(obj) as string;

                prop.SetValue(obj, rec.Value);
                applied++;
            }

            return applied;
        }

        private static PropertyInfo ResolveWritableStringProperty(
            Type entityType,
            Dictionary<string, PropertyInfo> cache,
            string fieldName)
        {
            if (string.IsNullOrWhiteSpace(fieldName))
                return null;

            if (cache.TryGetValue(fieldName, out PropertyInfo cached))
                return cached;

            PropertyInfo prop = entityType.GetProperty(fieldName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop == null || !prop.CanWrite || prop.PropertyType != typeof(string))
                prop = null;

            cache[fieldName] = prop;
            return prop;
        }

        private static List<(int Index, object[] Values)> RemapRows(
            List<(int Index, object[] Values)> sourceRows,
            DBMapping sourceMapping,
            DBMapping targetMapping)
        {
            Dictionary<string, int> srcIdxByName = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < sourceMapping.Properties.Count; i++)
                srcIdxByName[sourceMapping.Properties[i].PropertyName] = i;

            int[] map = new int[targetMapping.Properties.Count];
            for (int t = 0; t < targetMapping.Properties.Count; t++)
                map[t] = srcIdxByName.TryGetValue(targetMapping.Properties[t].PropertyName, out int srcIdx) ? srcIdx : -1;

            List<(int Index, object[] Values)> result = new List<(int, object[])>(sourceRows.Count);
            foreach ((int rowIndex, object[] srcVals) in sourceRows)
            {
                object[] dstVals = new object[targetMapping.Properties.Count];
                for (int t = 0; t < targetMapping.Properties.Count; t++)
                {
                    if (map[t] >= 0 && map[t] < srcVals.Length)
                        dstVals[t] = srcVals[map[t]];
                }

                result.Add((rowIndex, dstVals));
            }

            return result;
        }

        private static (string Version, byte[] Sha256, byte[] Payload) ReadAndVerifyPayload(string path)
        {
            using FileStream fs = File.OpenRead(path);
            using BinaryReader reader = new BinaryReader(fs, Encoding.UTF8);

            byte[] magic = reader.ReadBytes(Magic.Length);
            if (!magic.AsSpan().SequenceEqual(Magic))
                throw new InvalidDataException($"Invalid snapshot magic header in '{path}'.");

            int formatVersion = reader.ReadInt32();
            if (formatVersion != CurrentFormatVersion)
                throw new InvalidDataException($"Unsupported snapshot format version {formatVersion} in '{path}'.");

            string version = reader.ReadString();
            byte[] expectedHash = reader.ReadBytes(32);
            if (expectedHash.Length != 32)
                throw new InvalidDataException($"Truncated SHA-256 digest in '{path}'.");

            int compressedLength = reader.ReadInt32();
            if (compressedLength < 0 || compressedLength > fs.Length - fs.Position)
                throw new InvalidDataException($"Invalid compressed payload length {compressedLength} in '{path}'.");

            byte[] compressedBytes = reader.ReadBytes(compressedLength);
            using MemoryStream compMs = new MemoryStream(compressedBytes);
            using GZipStream gzip = new GZipStream(compMs, CompressionMode.Decompress);
            using MemoryStream payloadMs = new MemoryStream();
            gzip.CopyTo(payloadMs);

            byte[] payload = payloadMs.ToArray();
            byte[] actualHash = SHA256.HashData(payload);
            if (!CryptographicOperations.FixedTimeEquals(expectedHash, actualHash))
                throw new InvalidDataException($"Snapshot SHA-256 verification failed for '{path}'.");

            return (version, actualHash, payload);
        }
    }
}
