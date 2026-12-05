using Library.MirDB;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Zircon.Persistence.Postgres
{
    public static class PostgresSchemaManager
    {
        public static void EnsureSchema(NpgsqlConnection conn, IEnumerable<PostgresTableMapping> mappings)
        {
            ArgumentNullException.ThrowIfNull(conn);
            ArgumentNullException.ThrowIfNull(mappings);

            using NpgsqlTransaction tx = conn.BeginTransaction();

            ExecNonQuery(conn, tx, @"
CREATE SCHEMA IF NOT EXISTS ""system"";
CREATE SCHEMA IF NOT EXISTS ""users"";

CREATE TABLE IF NOT EXISTS ""system"".""_collection_sequences"" (
    ""table_name"" TEXT PRIMARY KEY,
    ""next_index"" INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS ""users"".""_collection_sequences"" (
    ""table_name"" TEXT PRIMARY KEY,
    ""next_index"" INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS ""system"".""localization_entries"" (
    ""id"" SERIAL PRIMARY KEY,
    ""entity_type"" TEXT NOT NULL,
    ""entity_index"" INTEGER NOT NULL,
    ""field_name"" TEXT NOT NULL,
    ""locale"" TEXT NOT NULL,
    ""value"" TEXT NOT NULL,
    CONSTRAINT ""uq_localization_entries_key"" UNIQUE (""entity_type"", ""entity_index"", ""field_name"", ""locale"")
);

CREATE INDEX IF NOT EXISTS ""ix_localization_entries_locale""
    ON ""system"".""localization_entries"" (""locale"");

CREATE TABLE IF NOT EXISTS ""public"".""_zircon_schema_metadata"" (
    ""schema_name"" TEXT NOT NULL,
    ""table_name"" TEXT NOT NULL,
    ""clr_type"" TEXT NOT NULL,
    ""updated_utc"" TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (""schema_name"", ""table_name"")
);
");

            StringBuilder ddl = new StringBuilder();
            foreach (PostgresTableMapping table in mappings)
            {
                ddl.Clear();
                ddl.Append($"CREATE TABLE IF NOT EXISTS {table.QualifiedName} (");
                ddl.Append("\"index\" INTEGER PRIMARY KEY");
                foreach (PostgresColumnMapping col in table.NonKeyColumns)
                    ddl.Append($", {PostgresNaming.QuoteIdent(col.ColumnName)} {col.TypeSpec.SqlType}");
                ddl.AppendLine(");");

                foreach (PostgresColumnMapping col in table.NonKeyColumns)
                    ddl.AppendLine($"ALTER TABLE {table.QualifiedName} ADD COLUMN IF NOT EXISTS {PostgresNaming.QuoteIdent(col.ColumnName)} {col.TypeSpec.SqlType};");

                foreach (PostgresColumnMapping col in table.NonKeyColumns)
                {
                    if (!col.IsForeignKey) continue;
                    string idxName = PostgresNaming.QuoteIdent($"ix_{table.SchemaName}_{table.TableName}_{col.ColumnName}");
                    ddl.AppendLine($"CREATE INDEX IF NOT EXISTS {idxName} ON {table.QualifiedName} ({PostgresNaming.QuoteIdent(col.ColumnName)});");
                }

                if (table.SchemaName == "users" && table.TableName == "account_info" &&
                    table.NonKeyColumns.Any(c => c.ColumnName == "e_mail_address"))
                {
                    ddl.AppendLine($"CREATE INDEX IF NOT EXISTS \"ix_users_account_info_email\" ON {table.QualifiedName} (\"e_mail_address\");");
                }

                if (table.SchemaName == "users" && table.TableName == "character_info" &&
                    table.NonKeyColumns.Any(c => c.ColumnName == "character_name"))
                {
                    ddl.AppendLine($"CREATE INDEX IF NOT EXISTS \"ix_users_character_info_name\" ON {table.QualifiedName} (\"character_name\");");
                }

                if (table.SchemaName == "users" && table.TableName == "guild_info" &&
                    table.NonKeyColumns.Any(c => c.ColumnName == "guild_name"))
                {
                    ddl.AppendLine($"CREATE INDEX IF NOT EXISTS \"ix_users_guild_info_name\" ON {table.QualifiedName} (\"guild_name\");");
                }

                ExecNonQuery(conn, tx, ddl.ToString());

                using NpgsqlCommand metaCmd = new NpgsqlCommand(@"
INSERT INTO ""public"".""_zircon_schema_metadata"" (""schema_name"", ""table_name"", ""clr_type"", ""updated_utc"")
VALUES (@schema, @table, @clr, NOW())
ON CONFLICT (""schema_name"", ""table_name"") DO UPDATE
    SET ""clr_type"" = EXCLUDED.""clr_type"",
        ""updated_utc"" = NOW();", conn, tx);
                metaCmd.Parameters.AddWithValue("@schema", table.SchemaName);
                metaCmd.Parameters.AddWithValue("@table", table.TableName);
                metaCmd.Parameters.AddWithValue("@clr", table.EntityType.FullName ?? table.EntityType.Name);
                metaCmd.ExecuteNonQuery();
            }

            tx.Commit();
        }

        private static void ExecNonQuery(NpgsqlConnection conn, NpgsqlTransaction tx, string sql)
        {
            using NpgsqlCommand cmd = new NpgsqlCommand(sql, conn, tx);
            cmd.ExecuteNonQuery();
        }
    }
}
