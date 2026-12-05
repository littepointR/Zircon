using Library.SystemModels;
using MirDB;
using System.Drawing;

namespace ServerAdmin.Services;

public sealed class MapGridService
{
    private readonly AdminDatabaseService _db;
    private readonly AdminOptions _options;

    public MapGridService(AdminDatabaseService db, AdminOptions options)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task<IReadOnlyList<MapSummaryDto>> GetMapsAsync(string search = null, CancellationToken ct = default)
    {
        string mapDir = _options.ResolveMapDirectory();

        return await _db.WithSessionLockAsync(session =>
        {
            DBCollection<MapInfo> maps = session.GetCollection<MapInfo>();
            DBCollection<SafeZoneInfo> safeZones = session.GetCollection<SafeZoneInfo>();
            DBCollection<RespawnInfo> respawns = session.GetCollection<RespawnInfo>();
            DBCollection<NPCInfo> npcs = session.GetCollection<NPCInfo>();
            DBCollection<MovementInfo> movements = session.GetCollection<MovementInfo>();

            Dictionary<int, int> safeZoneCounts = safeZones.Binding
                .Where(s => s.Region?.Map != null)
                .GroupBy(s => s.Region.Map.Index)
                .ToDictionary(g => g.Key, g => g.Count());
            Dictionary<int, int> respawnCounts = respawns.Binding
                .Where(r => r.Region?.Map != null)
                .GroupBy(r => r.Region.Map.Index)
                .ToDictionary(g => g.Key, g => g.Count());
            Dictionary<int, int> npcCounts = npcs.Binding
                .Where(n => n.Region?.Map != null)
                .GroupBy(n => n.Region.Map.Index)
                .ToDictionary(g => g.Key, g => g.Count());
            Dictionary<int, int> moveCounts = movements.Binding
                .Where(m => m.SourceRegion?.Map != null)
                .GroupBy(m => m.SourceRegion.Map.Index)
                .ToDictionary(g => g.Key, g => g.Count());

            IEnumerable<MapInfo> query = maps.Binding;
            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                query = query.Where(m =>
                    (m.FileName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (m.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    m.Index.ToString() == term);
            }

            List<MapSummaryDto> list = new List<MapSummaryDto>();
            foreach (MapInfo map in query.OrderBy(m => m.Index))
            {
                string filePath = ResolveMapFilePath(mapDir, map.FileName);
                bool exists = File.Exists(filePath);
                (int w, int h) = exists ? ReadMapDimensions(filePath) : (0, 0);

                list.Add(new MapSummaryDto(
                    Index: map.Index,
                    FileName: map.FileName ?? string.Empty,
                    Description: map.Description ?? string.Empty,
                    MapFileExists: exists,
                    Width: w,
                    Height: h,
                    RegionCount: map.Regions?.Count ?? 0,
                    SafeZoneCount: safeZoneCounts.GetValueOrDefault(map.Index),
                    SpawnCount: respawnCounts.GetValueOrDefault(map.Index),
                    NpcCount: npcCounts.GetValueOrDefault(map.Index),
                    MovementCount: moveCounts.GetValueOrDefault(map.Index)));
            }

            return (IReadOnlyList<MapSummaryDto>)list;
        }, ct).ConfigureAwait(false);
    }

    public async Task<MapOverlayDataDto> GetMapOverlayAsync(int mapIndex, CancellationToken ct = default)
    {
        string mapDir = _options.ResolveMapDirectory();

        return await _db.WithSessionLockAsync(session =>
        {
            MapInfo map = session.GetCollection<MapInfo>().Binding.FirstOrDefault(m => m.Index == mapIndex)
                ?? throw new KeyNotFoundException($"MapInfo #{mapIndex} not found.");

            string filePath = ResolveMapFilePath(mapDir, map.FileName);
            bool exists = File.Exists(filePath);
            int width = 0, height = 0, walkableCount = 0;
            string bitsetBase64 = string.Empty;

            if (exists)
            {
                (width, height, byte[] packed, int walkable) = ParseWalkableGrid(filePath);
                walkableCount = walkable;
                bitsetBase64 = Convert.ToBase64String(packed);
            }

            int resolveWidth = Math.Max(width, 1);

            List<MapOverlayRegionDto> regions = new List<MapOverlayRegionDto>();
            if (map.Regions != null)
            {
                foreach (MapRegion region in map.Regions.OrderBy(r => r.Index))
                {
                    HashSet<Point> pts = region.GetPoints(resolveWidth);
                    List<MapPointDto> dtoPts = pts.Select(p => new MapPointDto(p.X, p.Y)).ToList();
                    regions.Add(new MapOverlayRegionDto(
                        region.Index,
                        region.Description ?? string.Empty,
                        region.RegionType.ToString(),
                        region.Size,
                        dtoPts.Count,
                        dtoPts));
                }
            }

            List<MapOverlayRegionDto> safeZones = session.GetCollection<SafeZoneInfo>().Binding
                .Where(sz => sz.Region?.Map?.Index == map.Index)
                .Select(sz =>
                {
                    HashSet<Point> pts = sz.Region.GetPoints(resolveWidth);
                    List<MapPointDto> dtoPts = pts.Select(p => new MapPointDto(p.X, p.Y)).ToList();
                    return new MapOverlayRegionDto(
                        sz.Region.Index,
                        $"SafeZone ({sz.StartClass})",
                        "SafeZone",
                        sz.Region.Size,
                        dtoPts.Count,
                        dtoPts);
                })
                .ToList();

            List<MapNpcMarkerDto> npcs = session.GetCollection<NPCInfo>().Binding
                .Where(n => n.Region?.Map?.Index == map.Index)
                .Select(n =>
                {
                    Point center = GetRegionAnchor(n.Region, resolveWidth);
                    return new MapNpcMarkerDto(n.Index, n.NPCName ?? string.Empty, n.Category.ToString(), n.Region.Index, center.X, center.Y);
                })
                .ToList();

            List<MapSpawnMarkerDto> spawns = session.GetCollection<RespawnInfo>().Binding
                .Where(r => r.Region?.Map?.Index == map.Index)
                .Select(r =>
                {
                    Point center = GetRegionAnchor(r.Region, resolveWidth);
                    return new MapSpawnMarkerDto(
                        r.Index,
                        r.Monster?.MonsterName ?? "Unknown",
                        r.Monster?.Level ?? 0,
                        r.Count,
                        r.Delay,
                        r.EventSpawn,
                        r.Region.Index,
                        center.X,
                        center.Y);
                })
                .ToList();

            List<MapMovementMarkerDto> movements = session.GetCollection<MovementInfo>().Binding
                .Where(m => m.SourceRegion?.Map?.Index == map.Index)
                .Select(m =>
                {
                    Point center = GetRegionAnchor(m.SourceRegion, resolveWidth);
                    return new MapMovementMarkerDto(
                        m.Index,
                        m.DestinationRegion?.Map?.FileName ?? string.Empty,
                        m.DestinationRegion?.Map?.Description ?? string.Empty,
                        m.Icon.ToString(),
                        m.SourceRegion.Index,
                        center.X,
                        center.Y);
                })
                .ToList();

            return new MapOverlayDataDto(
                MapIndex: map.Index,
                FileName: map.FileName ?? string.Empty,
                Description: map.Description ?? string.Empty,
                MapFileExists: exists,
                Width: width,
                Height: height,
                WalkableBitsetBase64: bitsetBase64,
                WalkableCellCount: walkableCount,
                Regions: regions,
                SafeZones: safeZones,
                Npcs: npcs,
                Spawns: spawns,
                Movements: movements);
        }, ct).ConfigureAwait(false);
    }

    public async Task<MapOverlayRegionDto> SaveRegionPointsAsync(
        int mapIndex,
        int regionIndex,
        IReadOnlyList<MapPointDto> points,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(points);

        return await _db.WithSessionLockAsync(session =>
        {
            MapInfo map = session.GetCollection<MapInfo>().Binding.FirstOrDefault(m => m.Index == mapIndex)
                ?? throw new KeyNotFoundException($"MapInfo #{mapIndex} not found.");
            MapRegion region = map.Regions?.FirstOrDefault(r => r.Index == regionIndex)
                ?? throw new KeyNotFoundException($"MapRegion #{regionIndex} not found on map #{mapIndex}.");

            Point[] distinct = points
                .DistinctBy(p => (p.X, p.Y))
                .Select(p => new Point(p.X, p.Y))
                .ToArray();

            region.BitRegion = null;
            region.PointRegion = distinct;
            region.Size = distinct.Length;

            session.Save(true);
            session.FlushAndWait();

            return new MapOverlayRegionDto(
                region.Index,
                region.Description ?? string.Empty,
                region.RegionType.ToString(),
                region.Size,
                distinct.Length,
                distinct.Select(p => new MapPointDto(p.X, p.Y)).ToList());
        }, ct).ConfigureAwait(false);
    }

    public static (int Width, int Height) ReadMapDimensions(string filePath)
    {
        using FileStream fs = File.OpenRead(filePath);
        Span<byte> header = stackalloc byte[28];
        if (fs.Read(header) < 28)
            return (0, 0);

        int width = (header[23] << 8) | header[22];
        int height = (header[25] << 8) | header[24];
        return (width, height);
    }

    public static (int Width, int Height, byte[] PackedWalkableBitset, int WalkableCount) ParseWalkableGrid(string filePath)
    {
        byte[] fileBytes = File.ReadAllBytes(filePath);
        if (fileBytes.Length < 28)
            return (0, 0, Array.Empty<byte>(), 0);

        int width = (fileBytes[23] << 8) | fileBytes[22];
        int height = (fileBytes[25] << 8) | fileBytes[24];
        if (width <= 0 || height <= 0)
            return (0, 0, Array.Empty<byte>(), 0);

        int offset = 28 + width * height / 4 * 3;
        int requiredLength = offset + width * height * 14;
        if (fileBytes.Length < requiredLength)
            return (width, height, new byte[(width * height + 7) / 8], 0);

        byte[] packed = new byte[(width * height + 7) / 8];
        int walkableCount = 0;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                byte flag = fileBytes[offset + (x * height + y) * 14];
                bool walkable = (flag & 0x02) == 2 && (flag & 0x01) == 1;
                if (!walkable) continue;

                int bitIndex = y * width + x;
                packed[bitIndex >> 3] |= (byte)(1 << (bitIndex & 7));
                walkableCount++;
            }
        }

        return (width, height, packed, walkableCount);
    }

    private static string ResolveMapFilePath(string mapDir, string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return string.Empty;
        string name = fileName.EndsWith(".map", StringComparison.OrdinalIgnoreCase) ? fileName : fileName + ".map";
        return Path.Combine(mapDir, name);
    }

    private static Point GetRegionAnchor(MapRegion region, int width)
    {
        if (region == null) return Point.Empty;
        HashSet<Point> pts = region.GetPoints(Math.Max(width, 1));
        if (pts.Count == 0) return Point.Empty;

        long sumX = 0, sumY = 0;
        foreach (Point p in pts)
        {
            sumX += p.X;
            sumY += p.Y;
        }
        return new Point((int)(sumX / pts.Count), (int)(sumY / pts.Count));
    }
}
