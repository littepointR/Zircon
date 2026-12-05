using Library.MirDB;
using MirDB;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;

namespace Library.Persistence
{
    public sealed record LocalizationRecord(
        string EntityType,
        int EntityIndex,
        string FieldName,
        string Locale,
        string Value);

    public sealed class RowSnapshot
    {
        public int Index { get; }
        public object[] Values { get; }

        public RowSnapshot(int index, object[] values)
        {
            Index = index;
            Values = values;
        }
    }

    public sealed class TableDelta
    {
        public Type EntityType { get; }
        public bool IsSystemData { get; }
        public int NextIndex { get; }
        public IReadOnlyList<RowSnapshot> Upserts { get; }
        public IReadOnlyList<int> Deletes { get; }

        public TableDelta(
            Type entityType,
            bool isSystemData,
            int nextIndex,
            IReadOnlyList<RowSnapshot> upserts,
            IReadOnlyList<int> deletes)
        {
            EntityType = entityType;
            IsSystemData = isSystemData;
            NextIndex = nextIndex;
            Upserts = upserts;
            Deletes = deletes;
        }

        public bool HasChanges => Upserts.Count > 0 || Deletes.Count > 0;
    }

    public sealed class PersistenceBatch
    {
        public IReadOnlyList<TableDelta> SystemDeltas { get; }
        public IReadOnlyList<TableDelta> UserDeltas { get; }
        public bool BumpSystemVersion { get; }

        public PersistenceBatch(
            IReadOnlyList<TableDelta> systemDeltas,
            IReadOnlyList<TableDelta> userDeltas,
            bool bumpSystemVersion = false)
        {
            SystemDeltas = systemDeltas;
            UserDeltas = userDeltas;
            BumpSystemVersion = bumpSystemVersion;
        }

        public bool IsEmpty => SystemDeltas.Count == 0 && UserDeltas.Count == 0 && !BumpSystemVersion;
    }

    public interface ISystemDefinitionStore
    {
        string GetSystemDatabaseVersion();
        IReadOnlyList<LocalizationRecord> LoadLocalizations(string locale);
        void ExportSystemSnapshot(Session session, string outputPath);
    }

    public interface IGameStateStore
    {
        bool HasPendingUserChanges();
        void FlushPendingAsync();
        void FlushAndWait();
    }

    public interface ISessionStorageBackend : IDisposable
    {
        bool SupportsIncrementalDeltas { get; }

        void Initialize(Session session, IReadOnlyDictionary<Type, ADBCollection> collections);

        bool LoadSystem(Session session, IReadOnlyDictionary<Type, ADBCollection> collections);

        void LoadUsers(Session session, IReadOnlyDictionary<Type, ADBCollection> collections);

        string ReadSystemVersion(Session session);

        void EnqueueCommit(PersistenceBatch batch, bool waitForCompletion);

        void FlushAndWait();
    }

    internal static class ValueCloneHelper
    {
        public static object CloneMutableValue(object value)
        {
            if (value == null) return null;

            switch (value)
            {
                case Stats stats:
                    var copy = new Stats();
                    foreach (KeyValuePair<Stat, int> pair in stats.Values)
                        copy.Values[pair.Key] = pair.Value;
                    return copy;
                case byte[] bytes:
                    return (byte[])bytes.Clone();
                case int[] ints:
                    return (int[])ints.Clone();
                case Point[] points:
                    return (Point[])points.Clone();
                case BitArray bits:
                    return new BitArray(bits);
                default:
                    return value;
            }
        }
    }
}
