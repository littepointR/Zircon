namespace ServerAdmin.Services;

public sealed record ServerCoreRuntimeMetricsDto(
    string WorldId,
    double UptimeSeconds,
    double TicksPerSecond,
    double TickP50Ms,
    double TickP95Ms,
    double TickP99Ms,
    int ConnectionsActive,
    int PlayersOnline,
    int MapsLoaded,
    int MapShardsActive,
    int ActiveObjects,
    long AoiQueriesTotal,
    long CrossMapTransfersTotal,
    double GcHeapMb);

public sealed record ServerTelemetrySnapshot(
    DateTime TimestampUtc,
    bool PostgresConnected,
    string PostgresVersion,
    double PostgresLatencyMs,
    bool ServerCoreReachable,
    double ServerCoreLatencyMs,
    string ServerCoreHost,
    int ServerCorePort,
    string SystemVersion,
    int SystemTableCount,
    int SystemRowCount,
    int UserTableCount,
    int UserRowCount,
    int AccountCount,
    int CharacterCount,
    int GuildCount,
    int MailCount,
    int LocalizationCount,
    double ProcessMemoryMb,
    string DatabaseSizePretty,
    string LastError = null,
    ServerCoreRuntimeMetricsDto Runtime = null);

public sealed record ColumnDescriptor(
    string Name,
    string DisplayType,
    string PropertyTypeName,
    bool IsPrimaryKey,
    bool IsForeignKey,
    string ForeignTypeName,
    bool IsReadOnly,
    IReadOnlyList<string> EnumOptions);

public sealed record TableDescriptor(
    string Name,
    string FullName,
    string Schema,
    string Category,
    bool IsSystemData,
    bool IsReadOnly,
    int RowCount,
    int HighWaterIndex,
    string IdentityField,
    IReadOnlyList<ColumnDescriptor> Columns);

public sealed record RowViewDto(
    int Index,
    string Summary,
    Dictionary<string, string> Values,
    Dictionary<string, string> ForeignLabels);

public sealed record TablePageResult(
    string TableName,
    int TotalCount,
    int Page,
    int PageSize,
    IReadOnlyList<RowViewDto> Rows);

public sealed record ForeignKeyOptionDto(
    int Index,
    string Label);

public sealed record BrokenForeignKeyDto(
    string SourceTable,
    int SourceIndex,
    string PropertyName,
    string ColumnName,
    string TargetTable,
    int MissingTargetIndex);

public sealed record OrphanReportDto(
    DateTime ScannedAtUtc,
    int TotalTablesScanned,
    long TotalRowsScanned,
    int TotalForeignKeyColumnsScanned,
    int TotalBrokenLinks,
    IReadOnlyList<BrokenForeignKeyDto> BrokenLinks);

public sealed record PublishSnapshotResult(
    bool Success,
    string NewVersion,
    string OutputPath,
    long ByteSize,
    string Message,
    DateTime PublishedAtUtc);

public sealed record AccountSummaryDto(
    int Index,
    string EMailAddress,
    string RealName,
    bool Activated,
    bool Admin,
    bool Banned,
    string BanReason,
    DateTime BanExpiry,
    DateTime CreationDate,
    DateTime LastLogin,
    string LastIP,
    long Gold,
    long GameGold,
    long HuntGold,
    int CharacterCount,
    IReadOnlyList<string> CharacterNames);

public sealed record CharacterSummaryDto(
    int Index,
    string CharacterName,
    string AccountEmail,
    string ClassName,
    string GenderName,
    int Level,
    int Rebirth,
    int Fame,
    string CurrentMap,
    int X,
    int Y,
    bool Deleted,
    DateTime LastLogin);

public sealed record GuildSummaryDto(
    int Index,
    string GuildName,
    int GuildLevel,
    int MemberLimit,
    int MemberCount,
    long GuildFunds,
    string GuildNotice);

public sealed record AuctionSummaryDto(
    int Index,
    string ItemName,
    string CharacterName,
    string AccountEmail,
    int Price,
    DateTime ConsignDate,
    string Message);

public sealed record AccountModerationRequest(
    bool? Admin,
    bool? Banned,
    string BanReason,
    DateTime? BanExpiryUtc,
    bool? Activated);

public sealed record AdminMailRequest(
    int AccountIndex,
    string Sender,
    string Subject,
    string Message,
    long GoldAmount,
    long GameGoldAmount,
    int ItemInfoIndex,
    long ItemCount);

public sealed record ConfigEntryDto(
    string Section,
    string Key,
    string Value,
    string ValueType,
    bool IsSensitive,
    bool IsReadOnly);

public sealed record ConfigSectionDto(
    string Name,
    IReadOnlyList<ConfigEntryDto> Entries);

public sealed record MapPointDto(int X, int Y);

public sealed record MapSummaryDto(
    int Index,
    string FileName,
    string Description,
    bool MapFileExists,
    int Width,
    int Height,
    int RegionCount,
    int SafeZoneCount,
    int SpawnCount,
    int NpcCount,
    int MovementCount);

public sealed record MapOverlayRegionDto(
    int Index,
    string Description,
    string RegionType,
    int Size,
    int PointCount,
    IReadOnlyList<MapPointDto> Points);

public sealed record MapNpcMarkerDto(
    int Index,
    string NPCName,
    string Category,
    int RegionIndex,
    int X,
    int Y);

public sealed record MapSpawnMarkerDto(
    int Index,
    string MonsterName,
    int MonsterLevel,
    int Count,
    int Delay,
    bool EventSpawn,
    int RegionIndex,
    int X,
    int Y);

public sealed record MapMovementMarkerDto(
    int Index,
    string DestinationMap,
    string DestinationDescription,
    string IconName,
    int SourceRegionIndex,
    int X,
    int Y);

public sealed record MapOverlayDataDto(
    int MapIndex,
    string FileName,
    string Description,
    bool MapFileExists,
    int Width,
    int Height,
    string WalkableBitsetBase64,
    int WalkableCellCount,
    IReadOnlyList<MapOverlayRegionDto> Regions,
    IReadOnlyList<MapOverlayRegionDto> SafeZones,
    IReadOnlyList<MapNpcMarkerDto> Npcs,
    IReadOnlyList<MapSpawnMarkerDto> Spawns,
    IReadOnlyList<MapMovementMarkerDto> Movements);

public sealed record LocalizationPageResult(
    int TotalCount,
    int Page,
    int PageSize,
    IReadOnlyList<string> Locales,
    IReadOnlyList<string> EntityTypes,
    IReadOnlyList<Library.Persistence.LocalizationRecord> Records);
