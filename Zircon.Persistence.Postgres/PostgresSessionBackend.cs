using Library.MirDB;
using Library.Persistence;
using Library.SystemModels;
using MirDB;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Zircon.Persistence.Postgres
{
    public sealed class PostgresSessionBackend : ISessionStorageBackend, IGameStateStore, ISystemDefinitionStore
    {
        private readonly string _connectionString;
        private readonly NpgsqlDataSource _dataSource;
        private readonly Dictionary<Type, PostgresTableMapping> _mappings = new Dictionary<Type, PostgresTableMapping>();
        private readonly Dictionary<Type, TableSqlSet> _sqlByType = new Dictionary<Type, TableSqlSet>();
        private readonly Channel<WriteJob> _writeChannel;
        private readonly Task _writerTask;
        private readonly CancellationTokenSource _shutdownCts = new CancellationTokenSource();

        private Session _attachedSession;
        private volatile Exception _fatalWriteError;
        private bool _disposed;

        private sealed record WriteJob(PersistenceBatch Batch, TaskCompletionSource Completion, bool IsFlushBarrier);

        private sealed record TableSqlSet(string SelectSql, string DeleteSql, string UpsertSql, string SequenceUpsertSql);

        public PostgresSessionBackend(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

            _connectionString = connectionString;
            _dataSource = NpgsqlDataSource.Create(connectionString);
            _writeChannel = Channel.CreateUnbounded<WriteJob>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            });
            _writerTask = Task.Run(ProcessWriteQueueAsync);
        }

        public bool SupportsIncrementalDeltas => true;

        public IReadOnlyDictionary<Type, PostgresTableMapping> TableMappings => _mappings;

        public void Initialize(Session session, IReadOnlyDictionary<Type, ADBCollection> collections)
        {
            _attachedSession = session ?? throw new ArgumentNullException(nameof(session));
            _mappings.Clear();
            _sqlByType.Clear();

            foreach (ADBCollection col in collections.Values)
            {
                PostgresTableMapping mapping = new PostgresTableMapping(col);
                _mappings[col.EntityType] = mapping;
                _sqlByType[col.EntityType] = BuildSqlSet(mapping);
            }

            using NpgsqlConnection conn = _dataSource.OpenConnection();
            PostgresSchemaManager.EnsureSchema(conn, _mappings.Values);
        }

        public bool LoadSystem(Session session, IReadOnlyDictionary<Type, ADBCollection> collections)
        {
            using NpgsqlConnection conn = _dataSource.OpenConnection();
            Dictionary<string, int> seqs = LoadSequences(conn, "system");
            bool anyLoaded = false;

            foreach (ADBCollection collection in collections.Values)
            {
                if (!collection.IsSystemCollection) continue;
                int rowCount = LoadCollection(conn, collection, seqs, session);
                if (rowCount > 0)
                    anyLoaded = true;
            }

            return anyLoaded;
        }

        public void LoadUsers(Session session, IReadOnlyDictionary<Type, ADBCollection> collections)
        {
            using NpgsqlConnection conn = _dataSource.OpenConnection();
            Dictionary<string, int> seqs = LoadSequences(conn, "users");

            foreach (ADBCollection collection in collections.Values)
            {
                if (collection.IsSystemCollection) continue;
                LoadCollection(conn, collection, seqs, session);
            }
        }

        public string ReadSystemVersion(Session session)
        {
            using NpgsqlConnection conn = _dataSource.OpenConnection();
            using NpgsqlCommand cmd = new NpgsqlCommand(@"
SELECT ""version"" FROM ""system"".""system_database_info""
WHERE ""name"" = @name
ORDER BY ""index"" ASC
LIMIT 1;", conn);
            cmd.Parameters.AddWithValue("@name", Session.SystemDatabaseInfoName);
            object scalar = cmd.ExecuteScalar();
            return scalar as string;
        }

        public void EnqueueCommit(PersistenceBatch batch, bool waitForCompletion)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ThrowIfFatalWriteError();

            if (batch == null || batch.IsEmpty)
            {
                if (waitForCompletion)
                    FlushAndWait();
                return;
            }

            TaskCompletionSource tcs = waitForCompletion
                ? new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)
                : null;

            if (!_writeChannel.Writer.TryWrite(new WriteJob(batch, tcs, IsFlushBarrier: false)))
                throw new InvalidOperationException("PostgreSQL write queue is closed.");

            if (tcs != null)
                tcs.Task.GetAwaiter().GetResult();
        }

        public void FlushAndWait()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ThrowIfFatalWriteError();

            TaskCompletionSource tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            if (_writeChannel.Writer.TryWrite(new WriteJob(null, tcs, IsFlushBarrier: true)))
                tcs.Task.GetAwaiter().GetResult();

            ThrowIfFatalWriteError();
        }

        public bool HasPendingUserChanges() => _attachedSession?.HasPendingUserChanges() ?? false;

        public void FlushPendingAsync() => _attachedSession?.FlushUserDeltaAsync();

        public string GetSystemDatabaseVersion() => ReadSystemVersion(_attachedSession);

        public IReadOnlyList<LocalizationRecord> LoadLocalizations(string locale = null)
        {
            using NpgsqlConnection conn = _dataSource.OpenConnection();
            using NpgsqlCommand cmd = string.IsNullOrWhiteSpace(locale)
                ? new NpgsqlCommand(@"SELECT ""entity_type"", ""entity_index"", ""field_name"", ""locale"", ""value"" FROM ""system"".""localization_entries"" ORDER BY ""entity_type"", ""entity_index"", ""field_name"", ""locale"";", conn)
                : new NpgsqlCommand(@"SELECT ""entity_type"", ""entity_index"", ""field_name"", ""locale"", ""value"" FROM ""system"".""localization_entries"" WHERE ""locale"" = @locale ORDER BY ""entity_type"", ""entity_index"", ""field_name"";", conn);

            if (!string.IsNullOrWhiteSpace(locale))
                cmd.Parameters.AddWithValue("@locale", locale);

            List<LocalizationRecord> list = new List<LocalizationRecord>();
            using NpgsqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new LocalizationRecord(
                    reader.GetString(0),
                    reader.GetInt32(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4)));
            }

            return list;
        }

        public void UpsertLocalizations(IEnumerable<LocalizationRecord> records)
        {
            ArgumentNullException.ThrowIfNull(records);
            List<LocalizationRecord> list = records.ToList();
            if (list.Count == 0) return;

            using NpgsqlConnection conn = _dataSource.OpenConnection();
            using NpgsqlTransaction tx = conn.BeginTransaction();
            const string sql = @"
INSERT INTO ""system"".""localization_entries"" (""entity_type"", ""entity_index"", ""field_name"", ""locale"", ""value"")
VALUES (@et, @ei, @fn, @loc, @val)
ON CONFLICT (""entity_type"", ""entity_index"", ""field_name"", ""locale"") DO UPDATE
    SET ""value"" = EXCLUDED.""value"";";

            const int chunkSize = 200;
            for (int offset = 0; offset < list.Count; offset += chunkSize)
            {
                using NpgsqlBatch batch = new NpgsqlBatch(conn, tx);
                int end = Math.Min(list.Count, offset + chunkSize);
                for (int i = offset; i < end; i++)
                {
                    LocalizationRecord r = list[i];
                    NpgsqlBatchCommand cmd = new NpgsqlBatchCommand(sql);
                    cmd.Parameters.AddWithValue("@et", r.EntityType);
                    cmd.Parameters.AddWithValue("@ei", r.EntityIndex);
                    cmd.Parameters.AddWithValue("@fn", r.FieldName);
                    cmd.Parameters.AddWithValue("@loc", r.Locale);
                    cmd.Parameters.AddWithValue("@val", r.Value ?? string.Empty);
                    batch.BatchCommands.Add(cmd);
                }

                batch.ExecuteNonQuery();
            }

            tx.Commit();
        }

        public void ExportSystemSnapshot(Session session, string outputPath)
        {
            IReadOnlyList<LocalizationRecord> localizations = LoadLocalizations();
            SystemSnapshotCodec.Export(session, localizations, outputPath);
        }

        public void ReplaceAllData(Session sourceSession, bool includeSystem, bool includeUsers)
        {
            ArgumentNullException.ThrowIfNull(sourceSession);
            FlushAndWait();

            if (_mappings.Count == 0)
                throw new InvalidOperationException("PostgresSessionBackend must be initialized before ReplaceAllData.");

            IReadOnlyDictionary<Type, ADBCollection> sourceCollections = sourceSession.GetAllCollections();

            using NpgsqlConnection conn = _dataSource.OpenConnection();
            using NpgsqlTransaction tx = conn.BeginTransaction();

            List<string> truncateTargets = new List<string>();
            if (includeSystem)
                truncateTargets.Add(@"""system"".""_collection_sequences""");
            if (includeUsers)
                truncateTargets.Add(@"""users"".""_collection_sequences""");

            foreach (PostgresTableMapping mapping in _mappings.Values)
            {
                if ((mapping.IsSystemData && includeSystem) || (!mapping.IsSystemData && includeUsers))
                    truncateTargets.Add(mapping.QualifiedName);
            }

            if (truncateTargets.Count > 0)
            {
                using NpgsqlCommand truncCmd = new NpgsqlCommand($"TRUNCATE TABLE {string.Join(", ", truncateTargets)};", conn, tx);
                truncCmd.ExecuteNonQuery();
            }

            foreach (ADBCollection col in sourceCollections.Values)
            {
                if (col.IsSystemCollection && !includeSystem) continue;
                if (!col.IsSystemCollection && !includeUsers) continue;
                if (!_mappings.TryGetValue(col.EntityType, out PostgresTableMapping mapping)) continue;

                TableDelta full = col.CaptureDelta(fullSnapshot: true, resetDirtyState: false);
                ExecuteTableDeltaAsync(conn, tx, mapping, _sqlByType[col.EntityType], full, CancellationToken.None).GetAwaiter().GetResult();
            }

            tx.Commit();
        }

        private async Task ProcessWriteQueueAsync()
        {
            try
            {
                while (await _writeChannel.Reader.WaitToReadAsync(_shutdownCts.Token).ConfigureAwait(false))
                {
                    while (_writeChannel.Reader.TryRead(out WriteJob job))
                    {
                        try
                        {
                            if (!job.IsFlushBarrier && job.Batch != null && !job.Batch.IsEmpty)
                            {
                                await ApplyBatchAsync(job.Batch, _shutdownCts.Token).ConfigureAwait(false);
                            }

                            job.Completion?.TrySetResult();
                        }
                        catch (Exception ex)
                        {
                            Interlocked.CompareExchange(ref _fatalWriteError, ex, null);
                            job.Completion?.TrySetException(ex);
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (_shutdownCts.IsCancellationRequested)
            {
                // Drain any remaining queued jobs before exiting cleanly.
                while (_writeChannel.Reader.TryRead(out WriteJob remaining))
                {
                    try
                    {
                        if (!remaining.IsFlushBarrier && remaining.Batch != null && !remaining.Batch.IsEmpty)
                        {
                            await ApplyBatchAsync(remaining.Batch, CancellationToken.None).ConfigureAwait(false);
                        }

                        remaining.Completion?.TrySetResult();
                    }
                    catch (Exception ex)
                    {
                        Interlocked.CompareExchange(ref _fatalWriteError, ex, null);
                        remaining.Completion?.TrySetException(ex);
                    }
                }
            }
            catch (Exception ex)
            {
                Interlocked.CompareExchange(ref _fatalWriteError, ex, null);
            }
        }

        private async Task ApplyBatchAsync(PersistenceBatch batch, CancellationToken ct)
        {
            await using NpgsqlConnection conn = await _dataSource.OpenConnectionAsync(ct).ConfigureAwait(false);
            await using NpgsqlTransaction tx = await conn.BeginTransactionAsync(ct).ConfigureAwait(false);

            foreach (TableDelta delta in batch.SystemDeltas)
            {
                if (_mappings.TryGetValue(delta.EntityType, out PostgresTableMapping mapping))
                    await ExecuteTableDeltaAsync(conn, tx, mapping, _sqlByType[delta.EntityType], delta, ct).ConfigureAwait(false);
            }

            foreach (TableDelta delta in batch.UserDeltas)
            {
                if (_mappings.TryGetValue(delta.EntityType, out PostgresTableMapping mapping))
                    await ExecuteTableDeltaAsync(conn, tx, mapping, _sqlByType[delta.EntityType], delta, ct).ConfigureAwait(false);
            }

            await tx.CommitAsync(ct).ConfigureAwait(false);
        }

        private static async Task ExecuteTableDeltaAsync(
            NpgsqlConnection conn,
            NpgsqlTransaction tx,
            PostgresTableMapping mapping,
            TableSqlSet sql,
            TableDelta delta,
            CancellationToken ct)
        {
            if (delta.Deletes.Count > 0)
            {
                await using NpgsqlCommand delCmd = new NpgsqlCommand(sql.DeleteSql, conn, tx);
                delCmd.Parameters.Add(new NpgsqlParameter("@ids", NpgsqlDbType.Array | NpgsqlDbType.Integer)
                {
                    Value = delta.Deletes.ToArray()
                });
                await delCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }

            const int chunkSize = 200;
            for (int offset = 0; offset < delta.Upserts.Count; offset += chunkSize)
            {
                int end = Math.Min(delta.Upserts.Count, offset + chunkSize);
                await using NpgsqlBatch pgBatch = new NpgsqlBatch(conn, tx);

                for (int r = offset; r < end; r++)
                {
                    RowSnapshot row = delta.Upserts[r];
                    NpgsqlBatchCommand cmd = new NpgsqlBatchCommand(sql.UpsertSql);
                    cmd.Parameters.Add(new NpgsqlParameter("@p0", NpgsqlDbType.Integer) { Value = row.Index });

                    for (int c = 0; c < mapping.NonKeyColumns.Count; c++)
                    {
                        PostgresColumnMapping col = mapping.NonKeyColumns[c];
                        object raw = row.Values[col.PropertyIndex];
                        cmd.Parameters.Add(new NpgsqlParameter($"@p{c + 1}", col.TypeSpec.ParameterDbType)
                        {
                            Value = col.TypeSpec.ToParameterValue(raw)
                        });
                    }

                    pgBatch.BatchCommands.Add(cmd);
                }

                await pgBatch.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }

            if (delta.NextIndex > 0 || delta.Upserts.Count > 0 || delta.Deletes.Count > 0)
            {
                await using NpgsqlCommand seqCmd = new NpgsqlCommand(sql.SequenceUpsertSql, conn, tx);
                seqCmd.Parameters.AddWithValue("@t", mapping.TableName);
                seqCmd.Parameters.AddWithValue("@n", delta.NextIndex);
                await seqCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }
        }

        private int LoadCollection(
            NpgsqlConnection conn,
            ADBCollection collection,
            Dictionary<string, int> seqs,
            Session session)
        {
            PostgresTableMapping mapping = _mappings[collection.EntityType];
            TableSqlSet sql = _sqlByType[collection.EntityType];

            int highWater = seqs.TryGetValue(mapping.TableName, out int seqVal) ? seqVal : 0;
            List<(int Index, object[] Values)> rows = new List<(int, object[])>();

            using (NpgsqlCommand cmd = new NpgsqlCommand(sql.SelectSql, conn))
            using (NpgsqlDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    int rowIndex = reader.GetInt32(0);
                    object[] values = new object[collection.EntityMapping.Properties.Count];
                    if (mapping.IndexPropertyPosition >= 0)
                        values[mapping.IndexPropertyPosition] = rowIndex;

                    for (int c = 0; c < mapping.NonKeyColumns.Count; c++)
                    {
                        PostgresColumnMapping col = mapping.NonKeyColumns[c];
                        values[col.PropertyIndex] = col.TypeSpec.FromReader(reader, c + 1);
                    }

                    rows.Add((rowIndex, values));
                }
            }

            collection.LoadFromRows(highWater, rows, session);
            return rows.Count;
        }

        private static Dictionary<string, int> LoadSequences(NpgsqlConnection conn, string schema)
        {
            Dictionary<string, int> seqs = new Dictionary<string, int>(StringComparer.Ordinal);
            using NpgsqlCommand cmd = new NpgsqlCommand($@"SELECT ""table_name"", ""next_index"" FROM {PostgresNaming.QuoteIdent(schema)}.""_collection_sequences"";", conn);
            using NpgsqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
                seqs[reader.GetString(0)] = reader.GetInt32(1);
            return seqs;
        }

        private static TableSqlSet BuildSqlSet(PostgresTableMapping mapping)
        {
            StringBuilder selectCols = new StringBuilder("\"index\"");
            StringBuilder insertCols = new StringBuilder("\"index\"");
            StringBuilder insertParams = new StringBuilder("@p0");
            StringBuilder updateAssigns = new StringBuilder();

            for (int c = 0; c < mapping.NonKeyColumns.Count; c++)
            {
                PostgresColumnMapping col = mapping.NonKeyColumns[c];
                string quoted = PostgresNaming.QuoteIdent(col.ColumnName);
                string param = $"@p{c + 1}";

                selectCols.Append(", ").Append(quoted);
                insertCols.Append(", ").Append(quoted);
                insertParams.Append(", ").Append(param);

                if (updateAssigns.Length > 0)
                    updateAssigns.Append(", ");
                updateAssigns.Append($"{quoted} = EXCLUDED.{quoted}");
            }

            string selectSql = $"SELECT {selectCols} FROM {mapping.QualifiedName} ORDER BY \"index\" ASC;";
            string deleteSql = $"DELETE FROM {mapping.QualifiedName} WHERE \"index\" = ANY(@ids);";
            string upsertSql = mapping.NonKeyColumns.Count == 0
                ? $"INSERT INTO {mapping.QualifiedName} (\"index\") VALUES (@p0) ON CONFLICT (\"index\") DO NOTHING;"
                : $"INSERT INTO {mapping.QualifiedName} ({insertCols}) VALUES ({insertParams}) ON CONFLICT (\"index\") DO UPDATE SET {updateAssigns};";
            string schemaIdent = PostgresNaming.QuoteIdent(mapping.SchemaName);
            string seqSql = $"INSERT INTO {schemaIdent}.\"_collection_sequences\" (\"table_name\", \"next_index\") VALUES (@t, @n) ON CONFLICT (\"table_name\") DO UPDATE SET \"next_index\" = GREATEST({schemaIdent}.\"_collection_sequences\".\"next_index\", EXCLUDED.\"next_index\");";

            return new TableSqlSet(selectSql, deleteSql, upsertSql, seqSql);
        }

        private void ThrowIfFatalWriteError()
        {
            Exception err = _fatalWriteError;
            if (err != null)
                ExceptionDispatchInfo.Capture(err).Throw();
        }

        public void Dispose()
        {
            if (_disposed) return;

            try
            {
                _writeChannel.Writer.TryComplete();
                _shutdownCts.Cancel();
                _writerTask.Wait(TimeSpan.FromSeconds(30));
            }
            catch
            {
            }
            finally
            {
                _disposed = true;
                _shutdownCts.Dispose();
                _dataSource.Dispose();
            }
        }
    }
}
