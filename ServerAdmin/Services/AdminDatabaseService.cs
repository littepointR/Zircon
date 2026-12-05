using Library;
using Library.MirDB;
using Library.Persistence;
using Library.SystemModels;
using MirDB;
using Npgsql;
using Server.DBModels;
using System.Collections;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Reflection;
using System.Text.Json;
using Zircon.Persistence.Postgres;

namespace ServerAdmin.Services;

public sealed class AdminDatabaseService : IDisposable
{
    private static readonly HttpClient RuntimeMetricsHttpClient = new()
    {
        Timeout = TimeSpan.FromMilliseconds(350)
    };
    private static readonly JsonSerializerOptions RuntimeMetricsJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };
    private readonly AdminOptions _options;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly NpgsqlDataSource _dataSource;
    private PostgresSessionBackend _backend;
    private Session _session;
    private string _lastConnectionError;

    public AdminDatabaseService(AdminOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        string connString = _options.ResolvePostgresConnectionString();
        _dataSource = NpgsqlDataSource.Create(connString);
        InitializeSessionNoLock(connString);
    }

    public Session Session => _session;
    public PostgresSessionBackend Backend => _backend;

    private void InitializeSessionNoLock(string connString)
    {
        _backend?.Dispose();
        _backend = new PostgresSessionBackend(connString);
        _session = new Session(SessionMode.Both, _backend);
        _session.Initialize(typeof(ItemInfo).Assembly, typeof(AccountInfo).Assembly);
        _lastConnectionError = null;
    }

    public async Task ReloadSessionAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            InitializeSessionNoLock(_options.ResolvePostgresConnectionString());
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<ServerTelemetrySnapshot> GetTelemetryAsync(CancellationToken ct = default)
    {
        bool pgOk = false;
        string pgVersion = "unavailable";
        double pgLatencyMs = 0;
        string dbSizePretty = "0 B";
        int locCount = 0;
        string pgError = null;

        try
        {
            Stopwatch sw = Stopwatch.StartNew();
            await using NpgsqlConnection conn = await _dataSource.OpenConnectionAsync(ct).ConfigureAwait(false);
            await using (NpgsqlCommand cmd = new NpgsqlCommand(@"
SELECT version(),
       pg_size_pretty(pg_database_size(current_database())),
       COALESCE((SELECT COUNT(*) FROM ""system"".""localization_entries""), 0);", conn))
            await using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
            {
                if (await reader.ReadAsync(ct).ConfigureAwait(false))
                {
                    string rawVer = reader.GetString(0);
                    int commaIdx = rawVer.IndexOf(',');
                    pgVersion = commaIdx > 0 ? rawVer[..commaIdx] : rawVer;
                    dbSizePretty = reader.GetString(1);
                    locCount = Convert.ToInt32(reader.GetInt64(2), CultureInfo.InvariantCulture);
                }
            }
            sw.Stop();
            pgLatencyMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
            pgOk = true;
        }
        catch (Exception ex)
        {
            pgError = ex.Message;
            _lastConnectionError = ex.Message;
        }

        (bool tcpOk, double tcpLatencyMs) = await ProbeServerCoreTcpAsync(_options.ServerCoreHost, _options.ServerCorePort, ct).ConfigureAwait(false);
        ServerCoreRuntimeMetricsDto runtimeMetrics = tcpOk
            ? await FetchRuntimeMetricsAsync(_options.ResolveServerCoreMetricsUrl(), ct).ConfigureAwait(false)
            : null;

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            IReadOnlyDictionary<Type, ADBCollection> cols = _session.GetAllCollections();
            int sysTables = 0, sysRows = 0, usrTables = 0, usrRows = 0;
            foreach (ADBCollection col in cols.Values)
            {
                if (col.IsSystemCollection)
                {
                    sysTables++;
                    sysRows += col.Count;
                }
                else
                {
                    usrTables++;
                    usrRows += col.Count;
                }
            }

            int accountCount = cols.TryGetValue(typeof(AccountInfo), out ADBCollection accCol) ? accCol.Count : 0;
            int charCount = cols.TryGetValue(typeof(CharacterInfo), out ADBCollection chrCol) ? chrCol.Count : 0;
            int guildCount = cols.TryGetValue(typeof(GuildInfo), out ADBCollection gldCol) ? gldCol.Count : 0;
            int mailCount = cols.TryGetValue(typeof(MailInfo), out ADBCollection mlCol) ? mlCol.Count : 0;

            return new ServerTelemetrySnapshot(
                TimestampUtc: DateTime.UtcNow,
                PostgresConnected: pgOk,
                PostgresVersion: pgVersion,
                PostgresLatencyMs: pgLatencyMs,
                ServerCoreReachable: tcpOk,
                ServerCoreLatencyMs: tcpLatencyMs,
                ServerCoreHost: _options.ServerCoreHost,
                ServerCorePort: _options.ServerCorePort,
                SystemVersion: _session.SystemDatabaseVersion ?? "unknown",
                SystemTableCount: sysTables,
                SystemRowCount: sysRows,
                UserTableCount: usrTables,
                UserRowCount: usrRows,
                AccountCount: accountCount,
                CharacterCount: charCount,
                GuildCount: guildCount,
                MailCount: mailCount,
                LocalizationCount: locCount,
                ProcessMemoryMb: Math.Round(Process.GetCurrentProcess().WorkingSet64 / (1024d * 1024d), 1),
                DatabaseSizePretty: dbSizePretty,
                LastError: pgError ?? _lastConnectionError,
                Runtime: runtimeMetrics);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<TableDescriptor>> GetTableDescriptorsAsync(bool includeUsers = true, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            List<TableDescriptor> list = new List<TableDescriptor>();
            foreach (ADBCollection col in _session.GetAllCollections().Values)
            {
                if (!includeUsers && !col.IsSystemCollection)
                    continue;

                list.Add(BuildTableDescriptorNoLock(col));
            }

            return list
                .OrderByDescending(t => t.IsSystemData)
                .ThenBy(t => t.Category, StringComparer.Ordinal)
                .ThenBy(t => t.Name, StringComparer.Ordinal)
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<TableDescriptor> GetTableDescriptorAsync(string tableName, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ADBCollection col = FindCollectionNoLock(tableName);
            return col == null ? null : BuildTableDescriptorNoLock(col);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<TablePageResult> QueryTableRowsAsync(string tableName, string search = null, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 500);

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ADBCollection col = FindCollectionNoLock(tableName)
                ?? throw new KeyNotFoundException($"Unknown table '{tableName}'.");

            IEnumerable<DBObject> query = col.EnumerateObjects();
            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                query = query.Where(ob => MatchesSearchNoLock(ob, col, term));
            }

            List<DBObject> matched = query.OrderBy(o => o.Index).ToList();
            List<DBObject> slice = matched.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            List<RowViewDto> rows = slice.Select(ob => BuildRowViewNoLock(ob, col)).ToList();

            return new TablePageResult(col.EntityType.Name, matched.Count, page, pageSize, rows);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<ForeignKeyOptionDto>> GetForeignKeyOptionsAsync(string targetTypeName, string search = null, int limit = 150, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ADBCollection col = FindCollectionNoLock(targetTypeName);
            if (col == null) return Array.Empty<ForeignKeyOptionDto>();

            IEnumerable<DBObject> items = col.EnumerateObjects().OrderBy(o => o.Index);
            List<ForeignKeyOptionDto> results = new List<ForeignKeyOptionDto>();
            string term = search?.Trim();

            foreach (DBObject item in items)
            {
                string label = MirValueCodec.DescribeEntity(item);
                if (!string.IsNullOrWhiteSpace(term) &&
                    !label.Contains(term, StringComparison.OrdinalIgnoreCase))
                    continue;

                results.Add(new ForeignKeyOptionDto(item.Index, label));
                if (results.Count >= limit)
                    break;
            }

            return results;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<RowViewDto> CreateSystemRowAsync(string tableName, Dictionary<string, string> fields, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ADBCollection col = FindCollectionNoLock(tableName)
                ?? throw new KeyNotFoundException($"Unknown table '{tableName}'.");
            if (!col.IsSystemCollection)
                throw new InvalidOperationException("Direct row creation is restricted to system tables.");
            if (col.IsReadOnlyCollection)
                throw new InvalidOperationException($"Table '{col.EntityType.Name}' is read-only.");

            MethodInfo createMethod = col.GetType().GetMethod("CreateNewObject", BindingFlags.Public | BindingFlags.Instance)
                ?? throw new InvalidOperationException($"Collection '{col.EntityType.Name}' does not expose CreateNewObject.");

            DBObject created = (DBObject)createMethod.Invoke(col, null);
            ApplyFieldValuesNoLock(created, col, fields);

            _session.Save(true);
            _session.FlushAndWait();

            return BuildRowViewNoLock(created, col);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<RowViewDto> UpdateSystemRowAsync(string tableName, int index, Dictionary<string, string> fields, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ADBCollection col = FindCollectionNoLock(tableName)
                ?? throw new KeyNotFoundException($"Unknown table '{tableName}'.");
            if (!col.IsSystemCollection)
                throw new InvalidOperationException("Direct row updates are restricted to system tables.");
            if (col.IsReadOnlyCollection)
                throw new InvalidOperationException($"Table '{col.EntityType.Name}' is read-only.");

            DBObject target = col.EnumerateObjects().FirstOrDefault(x => x.Index == index)
                ?? throw new KeyNotFoundException($"{col.EntityType.Name} row #{index} not found.");

            ApplyFieldValuesNoLock(target, col, fields);

            _session.Save(true);
            _session.FlushAndWait();

            return BuildRowViewNoLock(target, col);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DeleteSystemRowAsync(string tableName, int index, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ADBCollection col = FindCollectionNoLock(tableName)
                ?? throw new KeyNotFoundException($"Unknown table '{tableName}'.");
            if (!col.IsSystemCollection)
                throw new InvalidOperationException("Direct row deletion is restricted to system tables.");

            DBObject target = col.EnumerateObjects().FirstOrDefault(x => x.Index == index)
                ?? throw new KeyNotFoundException($"{col.EntityType.Name} row #{index} not found.");

            target.Delete();
            _session.Save(true);
            _session.FlushAndWait();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<string> ExportTableJsonAsync(string tableName, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ADBCollection col = FindCollectionNoLock(tableName)
                ?? throw new KeyNotFoundException($"Unknown table '{tableName}'.");

            List<Dictionary<string, string>> payload = col.EnumerateObjects()
                .OrderBy(o => o.Index)
                .Select(o => BuildRowViewNoLock(o, col).Values)
                .ToList();

            return JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<PublishSnapshotResult> PublishSystemSnapshotAsync(string explicitOutputPath = null, bool bumpVersion = true, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            string outPath = string.IsNullOrWhiteSpace(explicitOutputPath)
                ? _options.ResolveSnapshotOutputPath()
                : Path.GetFullPath(explicitOutputPath);

            if (bumpVersion)
            {
                _session.BumpSystemVersion();
                _session.Save(true);
                _session.FlushAndWait();
            }

            string dir = Path.GetDirectoryName(outPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            _backend.ExportSystemSnapshot(_session, outPath);
            FileInfo fi = new FileInfo(outPath);

            return new PublishSnapshotResult(
                Success: true,
                NewVersion: _session.SystemDatabaseVersion ?? string.Empty,
                OutputPath: outPath,
                ByteSize: fi.Exists ? fi.Length : 0,
                Message: $"Published snapshot v{_session.SystemDatabaseVersion} ({fi.Length:N0} bytes).",
                PublishedAtUtc: DateTime.UtcNow);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<LocalizationPageResult> GetLocalizationsAsync(
        string locale = null,
        string entityType = null,
        string search = null,
        int page = 1,
        int pageSize = 100,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 500);

        IReadOnlyList<LocalizationRecord> all = await Task.Run(() => _backend.LoadLocalizations(null), ct).ConfigureAwait(false);
        List<string> locales = all.Select(r => r.Locale).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
        List<string> entityTypes = all.Select(r => r.EntityType).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();

        IEnumerable<LocalizationRecord> filtered = all;
        if (!string.IsNullOrWhiteSpace(locale))
            filtered = filtered.Where(r => string.Equals(r.Locale, locale.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(entityType))
            filtered = filtered.Where(r => string.Equals(r.EntityType, entityType.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            filtered = filtered.Where(r =>
                r.EntityType.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.FieldName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (r.Value?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                r.EntityIndex.ToString(CultureInfo.InvariantCulture).Contains(term, StringComparison.Ordinal));
        }

        List<LocalizationRecord> materialized = filtered.ToList();
        List<LocalizationRecord> slice = materialized.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new LocalizationPageResult(materialized.Count, page, pageSize, locales, entityTypes, slice);
    }

    public async Task UpsertLocalizationAsync(LocalizationRecord record, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (string.IsNullOrWhiteSpace(record.EntityType) ||
            string.IsNullOrWhiteSpace(record.FieldName) ||
            string.IsNullOrWhiteSpace(record.Locale))
        {
            throw new ArgumentException("EntityType, FieldName, and Locale are required.");
        }

        await Task.Run(() => _backend.UpsertLocalizations([record]), ct).ConfigureAwait(false);
    }

    public async Task DeleteLocalizationAsync(string entityType, int entityIndex, string fieldName, string locale, CancellationToken ct = default)
    {
        await using NpgsqlConnection conn = await _dataSource.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using NpgsqlCommand cmd = new NpgsqlCommand(@"
DELETE FROM ""system"".""localization_entries""
WHERE ""entity_type"" = @et AND ""entity_index"" = @ei AND ""field_name"" = @fn AND ""locale"" = @loc;", conn);
        cmd.Parameters.AddWithValue("@et", entityType);
        cmd.Parameters.AddWithValue("@ei", entityIndex);
        cmd.Parameters.AddWithValue("@fn", fieldName);
        cmd.Parameters.AddWithValue("@loc", locale);
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<AccountSummaryDto>> GetAccountsAsync(string search = null, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            DBCollection<AccountInfo> accounts = _session.GetCollection<AccountInfo>();
            IEnumerable<AccountInfo> query = accounts.Binding;
            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                query = query.Where(a =>
                    (a.EMailAddress?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (a.RealName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (a.LastIP?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    a.Index.ToString(CultureInfo.InvariantCulture) == term ||
                    (a.Characters?.Any(c => c.CharacterName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ?? false));
            }

            return query
                .OrderByDescending(a => a.LastLogin)
                .ThenBy(a => a.Index)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(a => new AccountSummaryDto(
                    a.Index,
                    a.EMailAddress ?? string.Empty,
                    a.RealName ?? string.Empty,
                    a.Activated,
                    a.Admin,
                    a.Banned,
                    a.BanReason ?? string.Empty,
                    a.BanExpiry,
                    a.CreationDate,
                    a.LastLogin,
                    a.LastIP ?? string.Empty,
                    GetCurrencyAmount(a, CurrencyType.Gold),
                    GetCurrencyAmount(a, CurrencyType.GameGold),
                    GetCurrencyAmount(a, CurrencyType.HuntGold),
                    a.Characters?.Count ?? 0,
                    a.Characters?.Select(c => $"{c.CharacterName} (Lv.{c.Level} {c.Class})").ToList() ?? new List<string>()))
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<AccountSummaryDto> UpdateAccountModerationAsync(int accountIndex, AccountModerationRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            DBCollection<AccountInfo> accounts = _session.GetCollection<AccountInfo>();
            AccountInfo acc = accounts.Binding.FirstOrDefault(a => a.Index == accountIndex)
                ?? throw new KeyNotFoundException($"Account #{accountIndex} not found.");

            if (req.Admin.HasValue)
                acc.Admin = req.Admin.Value;

            if (req.Activated.HasValue)
                acc.Activated = req.Activated.Value;

            if (req.Banned.HasValue)
            {
                acc.Banned = req.Banned.Value;
                if (req.Banned.Value)
                {
                    acc.BanReason = req.BanReason ?? "Banned by administrator.";
                    acc.BanExpiry = req.BanExpiryUtc ?? DateTime.UtcNow.AddYears(10);
                }
                else
                {
                    acc.BanReason = string.Empty;
                    acc.BanExpiry = DateTime.MinValue;
                }
            }
            else if (req.BanReason != null)
            {
                acc.BanReason = req.BanReason;
            }

            _session.Save(true);
            _session.FlushAndWait();

            return new AccountSummaryDto(
                acc.Index,
                acc.EMailAddress ?? string.Empty,
                acc.RealName ?? string.Empty,
                acc.Activated,
                acc.Admin,
                acc.Banned,
                acc.BanReason ?? string.Empty,
                acc.BanExpiry,
                acc.CreationDate,
                acc.LastLogin,
                acc.LastIP ?? string.Empty,
                GetCurrencyAmount(acc, CurrencyType.Gold),
                GetCurrencyAmount(acc, CurrencyType.GameGold),
                GetCurrencyAmount(acc, CurrencyType.HuntGold),
                acc.Characters?.Count ?? 0,
                acc.Characters?.Select(c => $"{c.CharacterName} (Lv.{c.Level} {c.Class})").ToList() ?? new List<string>());
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<int> SendAdminMailAsync(AdminMailRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            DBCollection<AccountInfo> accounts = _session.GetCollection<AccountInfo>();
            AccountInfo acc = accounts.Binding.FirstOrDefault(a => a.Index == req.AccountIndex)
                ?? throw new KeyNotFoundException($"Account #{req.AccountIndex} not found.");

            DBCollection<MailInfo> mails = _session.GetCollection<MailInfo>();
            MailInfo mail = mails.CreateNewObject();
            mail.Account = acc;
            mail.Sender = string.IsNullOrWhiteSpace(req.Sender) ? "GM Console" : req.Sender.Trim();
            mail.Subject = string.IsNullOrWhiteSpace(req.Subject) ? "Administrator Notice" : req.Subject.Trim();
            mail.Message = req.Message ?? string.Empty;
            mail.Date = DateTime.UtcNow;

            if (req.GoldAmount > 0)
            {
                CurrencyInfo goldCur = _session.GetCollection<CurrencyInfo>().Binding.FirstOrDefault(c => c.Type == CurrencyType.Gold);
                if (goldCur?.DropItem != null)
                {
                    UserItem goldItem = CreateBasicUserItemNoLock(goldCur.DropItem, req.GoldAmount, mail.Items.Count);
                    goldItem.Mail = mail;
                    mail.HasItem = true;
                }
                else
                {
                    AddCurrencyNoLock(acc, CurrencyType.Gold, req.GoldAmount);
                }
            }

            if (req.GameGoldAmount > 0)
                AddCurrencyNoLock(acc, CurrencyType.GameGold, req.GameGoldAmount);

            if (req.ItemInfoIndex > 0)
            {
                ItemInfo itemDef = _session.GetCollection<ItemInfo>().Binding.FirstOrDefault(i => i.Index == req.ItemInfoIndex)
                    ?? throw new KeyNotFoundException($"ItemInfo #{req.ItemInfoIndex} not found.");

                long count = Math.Clamp(req.ItemCount <= 0 ? 1 : req.ItemCount, 1, Math.Max(1, itemDef.StackSize));
                UserItem attached = CreateBasicUserItemNoLock(itemDef, count, mail.Items.Count);
                attached.Mail = mail;
                mail.HasItem = true;
            }

            _session.Save(true);
            _session.FlushAndWait();
            return mail.Index;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<CharacterSummaryDto>> GetCharactersAsync(string search = null, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            DBCollection<CharacterInfo> chars = _session.GetCollection<CharacterInfo>();
            IEnumerable<CharacterInfo> query = chars.Binding;
            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                query = query.Where(c =>
                    (c.CharacterName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (c.Account?.EMailAddress?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (c.CurrentMap?.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            return query
                .OrderByDescending(c => c.Level)
                .ThenBy(c => c.Index)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new CharacterSummaryDto(
                    c.Index,
                    c.CharacterName ?? string.Empty,
                    c.Account?.EMailAddress ?? string.Empty,
                    c.Class.ToString(),
                    c.Gender.ToString(),
                    c.Level,
                    c.Rebirth,
                    c.Fame,
                    c.CurrentMap != null ? $"{c.CurrentMap.FileName} ({c.CurrentMap.Description})" : "Unknown",
                    c.CurrentLocation.X,
                    c.CurrentLocation.Y,
                    c.Deleted,
                    c.LastLogin))
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<GuildSummaryDto>> GetGuildsAsync(string search = null, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            DBCollection<GuildInfo> guilds = _session.GetCollection<GuildInfo>();
            IEnumerable<GuildInfo> query = guilds.Binding;
            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                query = query.Where(g => g.GuildName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false);
            }

            return query
                .OrderByDescending(g => g.GuildLevel)
                .ThenBy(g => g.Index)
                .Select(g => new GuildSummaryDto(
                    g.Index,
                    g.GuildName ?? string.Empty,
                    g.GuildLevel,
                    g.MemberLimit,
                    g.Members?.Count ?? 0,
                    g.GuildFunds,
                    g.GuildNotice ?? string.Empty))
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<AuctionSummaryDto>> GetAuctionsAsync(string search = null, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            DBCollection<AuctionInfo> auctions = _session.GetCollection<AuctionInfo>();
            IEnumerable<AuctionInfo> query = auctions.Binding;
            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                query = query.Where(a =>
                    (a.Item?.Info?.ItemName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (a.Character?.CharacterName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (a.Account?.EMailAddress?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            return query
                .OrderByDescending(a => a.ConsignDate)
                .Take(200)
                .Select(a => new AuctionSummaryDto(
                    a.Index,
                    a.Item?.Info?.ItemName ?? "(Missing Item)",
                    a.Character?.CharacterName ?? string.Empty,
                    a.Account?.EMailAddress ?? string.Empty,
                    a.Price,
                    a.ConsignDate,
                    a.Message ?? string.Empty))
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<OrphanReportDto> RunOrphanDiagnosticsAsync(CancellationToken ct = default)
    {
        List<PostgresTableMapping> mappings;
        Dictionary<Type, PostgresTableMapping> byType;
        long totalRows = 0;

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            IReadOnlyDictionary<Type, ADBCollection> cols = _session.GetAllCollections();
            mappings = cols.Values.Select(c => new PostgresTableMapping(c)).ToList();
            byType = mappings.ToDictionary(m => m.EntityType, m => m);
            foreach (ADBCollection col in cols.Values)
                totalRows += col.Count;
        }
        finally
        {
            _gate.Release();
        }

        List<BrokenForeignKeyDto> broken = new List<BrokenForeignKeyDto>();
        int fkColumnsScanned = 0;

        await using NpgsqlConnection conn = await _dataSource.OpenConnectionAsync(ct).ConfigureAwait(false);
        foreach (PostgresTableMapping src in mappings)
        {
            foreach (PostgresColumnMapping col in src.NonKeyColumns)
            {
                if (!col.IsForeignKey || col.ValueInfo.Property == null) continue;
                if (!byType.TryGetValue(col.ValueInfo.Property.PropertyType, out PostgresTableMapping tgt)) continue;

                fkColumnsScanned++;
                string colIdent = PostgresNaming.QuoteIdent(col.ColumnName);
                string sql = $@"
SELECT src.""index"", src.{colIdent}
FROM {src.QualifiedName} AS src
LEFT JOIN {tgt.QualifiedName} AS tgt ON tgt.""index"" = src.{colIdent}
WHERE src.{colIdent} IS NOT NULL AND src.{colIdent} > 0 AND tgt.""index"" IS NULL
LIMIT 100;";

                await using NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
                await using NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                while (await reader.ReadAsync(ct).ConfigureAwait(false))
                {
                    broken.Add(new BrokenForeignKeyDto(
                        SourceTable: $"{src.SchemaName}.{src.TableName}",
                        SourceIndex: reader.GetInt32(0),
                        PropertyName: col.ValueInfo.PropertyName,
                        ColumnName: col.ColumnName,
                        TargetTable: $"{tgt.SchemaName}.{tgt.TableName}",
                        MissingTargetIndex: reader.GetInt32(1)));
                }
            }
        }

        return new OrphanReportDto(
            ScannedAtUtc: DateTime.UtcNow,
            TotalTablesScanned: mappings.Count,
            TotalRowsScanned: totalRows,
            TotalForeignKeyColumnsScanned: fkColumnsScanned,
            TotalBrokenLinks: broken.Count,
            BrokenLinks: broken);
    }

    private UserItem CreateBasicUserItemNoLock(ItemInfo info, long count, int slot)
    {
        UserItem item = _session.GetCollection<UserItem>().CreateNewObject();
        item.Info = info;
        item.Count = count;
        item.Slot = slot;
        item.CurrentDurability = info.Durability;
        item.MaxDurability = info.Durability;
        item.Colour = Color.White;
        return item;
    }

    private void AddCurrencyNoLock(AccountInfo account, CurrencyType currencyType, long delta)
    {
        if (delta == 0) return;

        UserCurrency existing = account.Currencies?.FirstOrDefault(c => c.Info?.Type == currencyType);
        if (existing != null)
        {
            existing.Amount += delta;
            return;
        }

        CurrencyInfo def = _session.GetCollection<CurrencyInfo>().Binding.FirstOrDefault(c => c.Type == currencyType);
        if (def == null) return;

        UserCurrency created = _session.GetCollection<UserCurrency>().CreateNewObject();
        created.Account = account;
        created.Info = def;
        created.Amount = delta;
    }

    private static long GetCurrencyAmount(AccountInfo acc, CurrencyType type)
        => acc.Currencies?.FirstOrDefault(c => c.Info?.Type == type)?.Amount ?? 0;

    private ADBCollection FindCollectionNoLock(string tableName)
    {
        if (string.IsNullOrWhiteSpace(tableName)) return null;
        string trimmed = tableName.Trim();

        foreach (ADBCollection col in _session.GetAllCollections().Values)
        {
            if (string.Equals(col.EntityType.Name, trimmed, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(col.EntityType.FullName, trimmed, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(PostgresNaming.GetTableName(col.EntityType), trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return col;
            }
        }

        return null;
    }

    private static TableDescriptor BuildTableDescriptorNoLock(ADBCollection col)
    {
        string schema = PostgresNaming.GetSchema(col.IsSystemCollection);
        string identityField = col.EntityMapping.Properties
            .FirstOrDefault(p => p.Property?.GetCustomAttribute<IsIdentityAttribute>() != null)?.PropertyName ?? nameof(DBObject.Index);

        List<ColumnDescriptor> columns = new List<ColumnDescriptor>(col.EntityMapping.Properties.Count);
        foreach (DBValue dbVal in col.EntityMapping.Properties)
        {
            if (dbVal.Property == null) continue;
            Type propType = dbVal.Property.PropertyType;
            bool isPk = dbVal.PropertyName == nameof(DBObject.Index);
            bool isFk = !isPk && propType.IsSubclassOf(typeof(DBObject));
            IReadOnlyList<string> enumOpts = propType.IsEnum
                ? Enum.GetNames(propType)
                : Array.Empty<string>();

            columns.Add(new ColumnDescriptor(
                Name: dbVal.PropertyName,
                DisplayType: MirValueCodec.GetDisplayTypeName(propType),
                PropertyTypeName: propType.Name,
                IsPrimaryKey: isPk,
                IsForeignKey: isFk,
                ForeignTypeName: isFk ? propType.Name : null,
                IsReadOnly: isPk || !dbVal.Property.CanWrite || MirValueCodec.IsComplexBinaryReadOnly(propType),
                EnumOptions: enumOpts));
        }

        return new TableDescriptor(
            Name: col.EntityType.Name,
            FullName: col.EntityType.FullName,
            Schema: schema,
            Category: ClassifyTable(col.EntityType.Name, col.IsSystemCollection),
            IsSystemData: col.IsSystemCollection,
            IsReadOnly: col.IsReadOnlyCollection,
            RowCount: col.Count,
            HighWaterIndex: col.HighWaterIndex,
            IdentityField: identityField,
            Columns: columns);
    }

    private static string ClassifyTable(string name, bool isSystem)
    {
        if (!isSystem) return "Users";
        if (name.StartsWith("Item", StringComparison.Ordinal) || name.StartsWith("Set", StringComparison.Ordinal) ||
            name.StartsWith("Crafting", StringComparison.Ordinal) || name.Contains("WeaponCraft", StringComparison.Ordinal) ||
            name.StartsWith("Refinement", StringComparison.Ordinal))
            return "Items & Crafting";
        if (name.StartsWith("Monster", StringComparison.Ordinal) || name.StartsWith("Drop", StringComparison.Ordinal) ||
            name.StartsWith("Respawn", StringComparison.Ordinal))
            return "Monsters & Drops";
        if (name.StartsWith("Map", StringComparison.Ordinal) || name.StartsWith("SafeZone", StringComparison.Ordinal) ||
            name.StartsWith("Movement", StringComparison.Ordinal) || name.StartsWith("Instance", StringComparison.Ordinal) ||
            name.StartsWith("Dungeon", StringComparison.Ordinal) || name.StartsWith("Castle", StringComparison.Ordinal) ||
            name.StartsWith("Conquest", StringComparison.Ordinal) || name.StartsWith("Mine", StringComparison.Ordinal) ||
            name.StartsWith("Guard", StringComparison.Ordinal))
            return "Maps & World";
        if (name.StartsWith("NPC", StringComparison.Ordinal) || name.StartsWith("Quest", StringComparison.Ordinal) ||
            name.StartsWith("Companion", StringComparison.Ordinal))
            return "NPCs & Quests";
        if (name.StartsWith("Magic", StringComparison.Ordinal) || name.StartsWith("Discipline", StringComparison.Ordinal) ||
            name.StartsWith("Level", StringComparison.Ordinal) || name.StartsWith("Milestone", StringComparison.Ordinal) ||
            name.StartsWith("Buff", StringComparison.Ordinal) || name.StartsWith("Event", StringComparison.Ordinal) ||
            name.StartsWith("Horse", StringComparison.Ordinal) || name.StartsWith("Fame", StringComparison.Ordinal))
            return "Combat & Progression";
        return "Economy & System";
    }

    private static bool MatchesSearchNoLock(DBObject ob, ADBCollection col, string term)
    {
        if (ob.Index.ToString(CultureInfo.InvariantCulture) == term)
            return true;

        foreach (DBValue dbVal in col.EntityMapping.Properties)
        {
            if (dbVal.Property == null) continue;
            Type propType = dbVal.Property.PropertyType;
            if (propType == typeof(byte[]) || propType == typeof(BitArray))
                continue;

            object val = dbVal.Property.GetValue(ob);
            if (val == null) continue;

            if (val is DBObject fk)
            {
                if (MirValueCodec.DescribeEntity(fk).Contains(term, StringComparison.OrdinalIgnoreCase))
                    return true;
                continue;
            }

            string formatted = MirValueCodec.FormatValue(val, propType);
            if (!string.IsNullOrEmpty(formatted) && formatted.Contains(term, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static RowViewDto BuildRowViewNoLock(DBObject ob, ADBCollection col)
    {
        Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
        Dictionary<string, string> fkLabels = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (DBValue dbVal in col.EntityMapping.Properties)
        {
            if (dbVal.Property == null) continue;
            object raw = dbVal.Property.GetValue(ob);
            values[dbVal.PropertyName] = MirValueCodec.FormatValue(raw, dbVal.Property.PropertyType);

            if (raw is DBObject fk && fk.Index > 0)
                fkLabels[dbVal.PropertyName] = MirValueCodec.DescribeEntity(fk);
        }

        return new RowViewDto(ob.Index, MirValueCodec.DescribeEntity(ob), values, fkLabels);
    }

    private void ApplyFieldValuesNoLock(DBObject entity, ADBCollection col, Dictionary<string, string> fields)
    {
        if (fields == null || fields.Count == 0) return;

        Dictionary<string, DBValue> props = col.EntityMapping.Properties
            .Where(p => p.Property != null)
            .ToDictionary(p => p.PropertyName, p => p, StringComparer.OrdinalIgnoreCase);

        foreach (KeyValuePair<string, string> kv in fields)
        {
            if (string.Equals(kv.Key, nameof(DBObject.Index), StringComparison.OrdinalIgnoreCase))
                continue;
            if (!props.TryGetValue(kv.Key, out DBValue dbVal))
                continue;
            Type propType = dbVal.Property.PropertyType;
            if (!dbVal.Property.CanWrite || MirValueCodec.IsComplexBinaryReadOnly(propType))
                continue;

            if (!MirValueCodec.TryParseValue(kv.Value, propType, _session, out object parsed, out string error))
                throw new ArgumentException($"{dbVal.PropertyName}: {error}");

            dbVal.Property.SetValue(entity, parsed);
        }
    }

    private static async Task<(bool Reachable, double LatencyMs)> ProbeServerCoreTcpAsync(string host, int port, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(host) || port <= 0)
            return (false, 0);

        try
        {
            using TcpClient client = new TcpClient();
            using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromMilliseconds(500));

            Stopwatch sw = Stopwatch.StartNew();
            await client.ConnectAsync(host, port, timeoutCts.Token).ConfigureAwait(false);
            sw.Stop();
            return (client.Connected, Math.Round(sw.Elapsed.TotalMilliseconds, 2));
        }
        catch
        {
            return (false, 0);
        }
    }

    private static async Task<ServerCoreRuntimeMetricsDto> FetchRuntimeMetricsAsync(string metricsUrl, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(metricsUrl))
            return null;

        try
        {
            using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromMilliseconds(350));
            return await RuntimeMetricsHttpClient.GetFromJsonAsync<ServerCoreRuntimeMetricsDto>(metricsUrl, RuntimeMetricsJsonOptions, timeoutCts.Token).ConfigureAwait(false);
        }
        catch
        {
            return null;
        }
    }

    internal async Task<T> WithSessionLockAsync<T>(Func<Session, T> action, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return action(_session);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        _session?.Dispose();
        _dataSource?.Dispose();
        _gate.Dispose();
    }
}
