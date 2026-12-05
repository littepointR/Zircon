using Library.Persistence;
using MirDB;
using System;
using System.Collections.Generic;

namespace Library.MirDB
{
    public abstract class ADBCollection
    {
        public abstract int Count { get; }

        public Type EntityType => Type;
        public bool IsSystemCollection => IsSystemData;
        public bool IsReadOnlyCollection => ReadOnly;
        public DBMapping EntityMapping => Mapping;
        public abstract int HighWaterIndex { get; set; }

        internal DBMapping Mapping { get; set; }

        internal bool IsSystemData { get; set; }

        internal Session Session { get; set; }

        internal Type Type { get; set; }
        internal bool ReadOnly { get; set; }

        public bool RaisePropertyChanges { get; set; }

        internal abstract bool HasChanges();
        internal abstract bool HasMigrations();
        internal abstract void Load(byte[] data, DBMapping mapping);
        internal abstract void SaveObjects();
        internal abstract byte[] GetSaveData();
        internal abstract void Delete(DBObject ob);

        internal abstract DBObject CreateObject();

        internal abstract DBObject GetObjectByIndex(int index);
        protected internal abstract DBObject GetObjectbyFieldName(string fieldName, object value);
        internal abstract void OnLoaded();

        internal abstract IEnumerable<DBObject> GetObjects();

        public IEnumerable<DBObject> EnumerateObjects() => GetObjects();

        public abstract void LoadFromRows(int highWaterIndex, IEnumerable<(int Index, object[] Values)> rows, Session session);

        public abstract TableDelta CaptureDelta(bool fullSnapshot = false, bool resetDirtyState = true);

        public abstract void ClearDirtyTracking();

        internal abstract void MarkDirty(DBObject ob);

        internal abstract void MarkFastDeleted(DBObject ob);
    }
}
