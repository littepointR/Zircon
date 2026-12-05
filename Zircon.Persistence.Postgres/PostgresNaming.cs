using Library.MirDB;
using MirDB;
using System;
using System.Collections.Generic;
using System.Text;

namespace Zircon.Persistence.Postgres
{
    public sealed record PostgresColumnMapping(
        int PropertyIndex,
        DBValue ValueInfo,
        string ColumnName,
        bool IsPrimaryKey,
        bool IsForeignKey,
        PostgresColumnSpec TypeSpec);

    public sealed class PostgresTableMapping
    {
        public Type EntityType { get; }
        public bool IsSystemData { get; }
        public string SchemaName { get; }
        public string TableName { get; }
        public string QualifiedName { get; }
        public IReadOnlyList<PostgresColumnMapping> Columns { get; }
        public IReadOnlyList<PostgresColumnMapping> NonKeyColumns { get; }
        public int IndexPropertyPosition { get; }

        public PostgresTableMapping(ADBCollection collection)
        {
            EntityType = collection.EntityType;
            IsSystemData = collection.IsSystemCollection;
            SchemaName = PostgresNaming.GetSchema(collection.IsSystemCollection);
            TableName = PostgresNaming.GetTableName(collection.EntityType);
            QualifiedName = $"{PostgresNaming.QuoteIdent(SchemaName)}.{PostgresNaming.QuoteIdent(TableName)}";

            List<PostgresColumnMapping> allCols = new List<PostgresColumnMapping>(collection.EntityMapping.Properties.Count);
            List<PostgresColumnMapping> nonKeys = new List<PostgresColumnMapping>(collection.EntityMapping.Properties.Count);
            HashSet<string> usedNames = new HashSet<string>(StringComparer.Ordinal) { "index" };
            int indexPos = -1;

            for (int i = 0; i < collection.EntityMapping.Properties.Count; i++)
            {
                DBValue dbVal = collection.EntityMapping.Properties[i];
                if (dbVal.Property == null) continue;

                bool isPrimaryKey = string.Equals(dbVal.PropertyName, nameof(DBObject.Index), StringComparison.Ordinal);
                bool isFk = !isPrimaryKey && dbVal.Property.PropertyType.IsSubclassOf(typeof(DBObject));

                string colName;
                if (isPrimaryKey)
                {
                    colName = "index";
                    indexPos = i;
                }
                else
                {
                    string candidate = PostgresNaming.GetColumnName(dbVal);
                    colName = candidate;
                    int suffix = 2;
                    while (!usedNames.Add(colName))
                        colName = $"{candidate}_{suffix++}";
                }

                PostgresColumnSpec spec = PostgresTypeMapper.Resolve(dbVal, isPrimaryKey, isFk);
                PostgresColumnMapping mapping = new PostgresColumnMapping(i, dbVal, colName, isPrimaryKey, isFk, spec);
                allCols.Add(mapping);
                if (!isPrimaryKey)
                    nonKeys.Add(mapping);
            }

            Columns = allCols;
            NonKeyColumns = nonKeys;
            IndexPropertyPosition = indexPos;
        }
    }

    public static class PostgresNaming
    {
        public static string GetSchema(bool isSystemData) => isSystemData ? "system" : "users";

        public static string GetTableName(Type entityType) => ToSnakeCase(entityType.Name);

        public static string GetColumnName(DBValue property)
        {
            if (string.Equals(property.PropertyName, nameof(DBObject.Index), StringComparison.Ordinal))
                return "index";

            string baseName = ToSnakeCase(property.PropertyName);
            if (property.Property != null && property.Property.PropertyType.IsSubclassOf(typeof(DBObject)))
                return baseName + "_index";

            return baseName;
        }

        public static string QuoteIdent(string identifier)
            => "\"" + identifier.Replace("\"", "\"\"") + "\"";

        public static string ToSnakeCase(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;

            StringBuilder sb = new StringBuilder(name.Length + 8);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsUpper(c))
                {
                    bool prevIsLowerOrDigit = i > 0 && (char.IsLower(name[i - 1]) || char.IsDigit(name[i - 1]));
                    bool prevIsUpperAndNextIsLower = i > 0 && char.IsUpper(name[i - 1]) && i + 1 < name.Length && char.IsLower(name[i + 1]);
                    if (prevIsLowerOrDigit || prevIsUpperAndNextIsLower)
                        sb.Append('_');

                    sb.Append(char.ToLowerInvariant(c));
                }
                else
                {
                    sb.Append(c);
                }
            }

            return sb.ToString();
        }
    }
}
