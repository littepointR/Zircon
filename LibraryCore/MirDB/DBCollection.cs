using Library.MirDB;
using Library.Persistence;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;

namespace MirDB
{
    public sealed class DBCollection<T> : ADBCollection where T : DBObject, new()
    {
        public int Index { get; set; }
        public override int HighWaterIndex { get => Index; set => Index = value; }

        public T this[int index] => Binding[index];
        public override int Count => Binding.Count;

        public IList<T> Binding;
        //private SortedDictionary<int, T> Dictionary = new SortedDictionary<int, T>(); //For Obtaining Keys.

        private bool VersionValid;
        private bool CollectionChanged;
        private List<T> SaveList;
        private readonly HashSet<T> DirtyObjects = new HashSet<T>();
        private readonly HashSet<int> PendingDeletes = new HashSet<int>();


        public DBCollection(Session session)
        {
            Type = typeof(T);
            Mapping = new DBMapping(session.Assemblies, Type);

            IsSystemData = Type.GetCustomAttribute<UserObjectAttribute>() == null;

            RaisePropertyChanges = IsSystemData;
            Session = session;

            ReadOnly = IsSystemData ? (Session.Mode & SessionMode.System) != SessionMode.System : (Session.Mode & SessionMode.Users) != SessionMode.Users;

            if (IsSystemData)
            {
                BindingList<T> binding = new BindingList<T>
                {
                    RaiseListChangedEvents = RaisePropertyChanges
                };

                binding.AddingNew += (o, e) => e.NewObject = CreateNew();
                Binding = binding;
            }
            else
                Binding = new List<T>();

        }

        private T CreateNew()
        {
            T ob = new T
            {
                Index = ++Index,
                Collection = this,
            };
            ob.OnCreated();

            return ob;
        }
        public T CreateNewObject()
        {
            T ob = CreateNew();

            Binding.Add(ob);
            CollectionChanged = true;

            return ob;
        }


        internal override DBObject GetObjectByIndex(int index)
        {
            index = FastFind(index);

            if (index >= 0) return Binding[index];

            return null;
        }
        protected internal override DBObject GetObjectbyFieldName(string fieldName, object value)
        {
            PropertyInfo info = Type.GetProperty(fieldName);

            if (info == null) return null;

            foreach (T ob in Binding)
            {
                if (info.GetValue(ob).Equals(value))
                    return ob;
            }

            return null;
        }
        internal override void Load(byte[] data, DBMapping mapping)
        {
            VersionValid = mapping.IsMatch(Mapping);
            DirtyObjects.Clear();
            PendingDeletes.Clear();

            using (MemoryStream mStream = new MemoryStream(data))
            using (BinaryReader reader = new BinaryReader(mStream))
            {
                Index = reader.ReadInt32();

                int count = reader.ReadInt32();

                for (int i = 0; i < count; i++)
                {
                    T ob = new T { Collection = this };
                    Binding.Add(ob);

                    ob.RawData = reader.ReadBytes(reader.ReadInt32());
                    ob.Load(mapping);
                    ob.MarkLoadedPersisted();
                }

            }
        }
        internal override bool HasChanges()
        {
            if (ReadOnly) return false;

            if (!VersionValid || CollectionChanged || DirtyObjects.Count > 0 || PendingDeletes.Count > 0) return true;

            foreach (T ob in Binding)
                if (!ob.IsTemporary && ob.IsModified)
                    return true;

            return false;
        }

        public override void LoadFromRows(int highWaterIndex, IEnumerable<(int Index, object[] Values)> rows, Session session)
        {
            DirtyObjects.Clear();
            PendingDeletes.Clear();

            int maxIndex = highWaterIndex;
            foreach ((int rowIndex, object[] values) in rows.OrderBy(r => r.Index))
            {
                if (rowIndex > maxIndex)
                    maxIndex = rowIndex;

                T ob = new T
                {
                    Index = rowIndex,
                    Collection = this,
                };

                for (int i = 0; i < Mapping.Properties.Count && i < values.Length; i++)
                {
                    DBValue dbValue = Mapping.Properties[i];
                    if (dbValue.Property == null) continue;
                    if (string.Equals(dbValue.PropertyName, nameof(DBObject.Index), StringComparison.Ordinal)) continue;

                    object val = values[i];

                    if (dbValue.Property.PropertyType.IsSubclassOf(typeof(DBObject)))
                    {
                        int targetIndex = val is int idx ? idx : (val is long lIdx ? (int)lIdx : 0);
                        if (targetIndex > 0)
                            session.RegisterRelationship(ob, dbValue.Property, targetIndex);
                        continue;
                    }

                    if (dbValue.Property.PropertyType.IsEnum)
                    {
                        if (val != null)
                            dbValue.Property.SetValue(ob, Enum.ToObject(dbValue.Property.PropertyType, val));
                        continue;
                    }

                    if (val != null)
                    {
                        if (dbValue.Property.PropertyType.IsInstanceOfType(val))
                            dbValue.Property.SetValue(ob, val);
                        else
                            dbValue.Property.SetValue(ob, Convert.ChangeType(val, dbValue.PropertyType));
                    }
                }

                ob.MarkLoadedPersisted();
                Binding.Add(ob);
            }

            Index = maxIndex;
            VersionValid = true;
            CollectionChanged = false;
        }

        public override TableDelta CaptureDelta(bool fullSnapshot = false, bool resetDirtyState = true)
        {
            if (!fullSnapshot && ReadOnly) return null;

            IEnumerable<T> candidates = fullSnapshot
                ? Binding.Where(x => !x.IsTemporary && !x.IsDeleted)
                : DirtyObjects.Where(x => !x.IsTemporary && !x.IsDeleted);

            List<RowSnapshot> upserts = new List<RowSnapshot>();
            foreach (T ob in candidates)
            {
                object[] values = new object[Mapping.Properties.Count];
                for (int i = 0; i < Mapping.Properties.Count; i++)
                {
                    DBValue dbValue = Mapping.Properties[i];
                    object raw = dbValue.Property.GetValue(ob);

                    if (dbValue.Property.PropertyType.IsSubclassOf(typeof(DBObject)))
                    {
                        values[i] = ((DBObject)raw)?.Index ?? 0;
                    }
                    else if (dbValue.Property.PropertyType.IsEnum)
                    {
                        values[i] = raw == null
                            ? Activator.CreateInstance(dbValue.PropertyType)
                            : Convert.ChangeType(raw, dbValue.PropertyType);
                    }
                    else
                    {
                        values[i] = ValueCloneHelper.CloneMutableValue(raw);
                    }
                }

                upserts.Add(new RowSnapshot(ob.Index, values));
            }

            List<int> deletes = fullSnapshot ? new List<int>() : PendingDeletes.ToList();

            if (resetDirtyState)
            {
                if (fullSnapshot)
                {
                    foreach (T ob in Binding)
                        if (!ob.IsTemporary && !ob.IsDeleted)
                            ob.MarkCleanPersisted();
                }
                else
                {
                    foreach (T ob in DirtyObjects)
                        if (!ob.IsTemporary && !ob.IsDeleted)
                            ob.MarkCleanPersisted();
                }

                DirtyObjects.Clear();
                PendingDeletes.Clear();
                CollectionChanged = false;
                VersionValid = true;
            }

            if (!fullSnapshot && upserts.Count == 0 && deletes.Count == 0)
                return null;

            return new TableDelta(Type, IsSystemData, Index, upserts, deletes);
        }

        public override void ClearDirtyTracking()
        {
            DirtyObjects.Clear();
            PendingDeletes.Clear();
            CollectionChanged = false;
            VersionValid = true;
        }

        internal override void MarkDirty(DBObject ob)
        {
            if (ReadOnly || ob == null || ob.IsTemporary || ob.IsDeleted) return;

            if (ob is T typed)
                DirtyObjects.Add(typed);
        }

        internal override void MarkFastDeleted(DBObject ob)
        {
            if (ReadOnly || ob == null) return;

            if (ob is T typed)
                DirtyObjects.Remove(typed);

            if (ob.IsPersisted)
            {
                PendingDeletes.Add(ob.Index);
                ob.IsPersisted = false;
            }
        }

        internal override bool HasMigrations()
        {
            foreach (T ob in Binding)
                if (!ob.IsTemporary && ob.MigrationApplied)
                    return true;

            return false;
        }

        internal override void SaveObjects()
        {
            if (ReadOnly || SaveList != null) return;

            SaveList = new List<T>(Binding.Count);

            foreach (T ob in Binding)
            {
                if (ob.IsTemporary) continue;

                if (!VersionValid || ob.IsModified)
                    ob.Save();

                SaveList.Add(ob);
            }

            VersionValid = true;
        }

        internal override byte[] GetSaveData()
        {
            using (MemoryStream mStream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(mStream))
            {
                writer.Write(Index);
                writer.Write(SaveList.Count);

                foreach (T ob in SaveList)
                {
                    writer.Write(ob.RawData.Length);
                    writer.Write(ob.RawData);
                }

                mStream.Seek(4, SeekOrigin.Begin);

                SaveList = null;
                CollectionChanged = false;
                return mStream.ToArray();
            }

        }


        internal override void Delete(DBObject ob)
        {
            if (ob is T typed)
                DirtyObjects.Remove(typed);

            if (ob.IsPersisted)
            {
                PendingDeletes.Add(ob.Index);
                ob.IsPersisted = false;
            }

            int index = FastFind(ob.Index);

            if (index >= 0) Binding.RemoveAt(index);
            CollectionChanged = true;
        }
        private int FastFind(int index)
        {
            int pos = 0;

            if (Binding.Count == 0) return -1;

            int shift = Binding.Count / 2;

            bool? dir = null;

            while (true)
            {
                shift = Math.Max(1, shift);

                int cur = Binding[pos].Index;
                if (cur == index) return pos;


                if (cur > index)
                {
                    pos -= shift;
                    shift /= 2;

                    if (pos <= -1) break;

                    if (shift == 0)
                    {
                        if (dir.HasValue && dir.Value) break;

                        dir = false;
                    }
                }
                else
                {
                    //Increase pos

                    pos += shift;
                    shift /= 2;

                    if (pos >= Binding.Count) break;

                    if (shift == 0)
                    {
                        if (dir.HasValue && !dir.Value) break;

                        dir = true;
                    }
                }

            }

            return -1;
        }

        internal override DBObject CreateObject()
        {
            return CreateNewObject();
        }

        internal override void OnLoaded()
        {
            foreach (T ob in Binding)
                ob.OnLoaded();
        }

        internal override IEnumerable<DBObject> GetObjects()
        {
            foreach (T ob in Binding)
                yield return ob;
        }
    }
}
