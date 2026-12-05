using Library;
using Library.MirDB;
using Library.SystemModels;
using MirDB;
using Server.DBModels;
using System.Collections;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace ServerAdmin.Services;

public static class MirValueCodec
{
    public static string GetDisplayTypeName(Type type)
    {
        if (type == null) return "unknown";
        if (type.IsSubclassOf(typeof(DBObject))) return $"FK:{type.Name}";
        if (type.IsEnum) return $"Enum:{type.Name}";
        if (type == typeof(BitArray)) return "BitArray";
        if (type == typeof(Point[])) return "Point[]";
        if (type == typeof(Stats)) return "Stats";
        if (type == typeof(DateTime)) return "DateTime";
        if (type == typeof(TimeSpan)) return "TimeSpan";
        return type.Name;
    }

    public static bool IsComplexBinaryReadOnly(Type type)
        => type == typeof(byte[]) || type == typeof(BitArray);

    public static string FormatValue(object value, Type propertyType)
    {
        if (value == null) return string.Empty;

        if (value is DBObject fkObj)
            return fkObj.Index > 0 ? fkObj.Index.ToString(CultureInfo.InvariantCulture) : string.Empty;

        if (propertyType.IsEnum)
            return value.ToString() ?? string.Empty;

        if (value is bool b)
            return b ? "true" : "false";

        if (value is DateTime dt)
            return dt == DateTime.MinValue ? string.Empty : dt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

        if (value is TimeSpan ts)
            return ts.ToString("c", CultureInfo.InvariantCulture);

        if (value is Point p)
            return $"{p.X},{p.Y}";

        if (value is Size s)
            return $"{s.Width},{s.Height}";

        if (value is Color c)
            return c.IsEmpty ? "#00000000" : $"#{c.ToArgb():X8}";

        if (value is int[] ints)
            return JsonSerializer.Serialize(ints);

        if (value is byte[] bytes)
            return Convert.ToBase64String(bytes);

        if (value is BitArray bits)
        {
            int setCount = 0;
            for (int i = 0; i < bits.Length; i++)
                if (bits[i]) setCount++;
            return $"BitArray({bits.Length}, set={setCount})";
        }

        if (value is Point[] pts)
        {
            int[][] pairs = new int[pts.Length][];
            for (int i = 0; i < pts.Length; i++)
                pairs[i] = [pts[i].X, pts[i].Y];
            return JsonSerializer.Serialize(pairs);
        }

        if (value is Stats stats)
        {
            Dictionary<string, int> dict = new Dictionary<string, int>(stats.Values.Count);
            foreach (KeyValuePair<Stat, int> kv in stats.Values.OrderBy(k => k.Key.ToString()))
                dict[kv.Key.ToString()] = kv.Value;
            return JsonSerializer.Serialize(dict);
        }

        if (value is IFormattable formattable)
            return formattable.ToString(null, CultureInfo.InvariantCulture);

        return value.ToString() ?? string.Empty;
    }

    public static bool TryParseValue(string raw, Type propertyType, Session session, out object parsed, out string error)
    {
        error = null;
        string trimmed = raw?.Trim() ?? string.Empty;

        try
        {
            if (propertyType.IsSubclassOf(typeof(DBObject)))
            {
                if (string.IsNullOrEmpty(trimmed) || trimmed == "0")
                {
                    parsed = null;
                    return true;
                }

                if (!int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int targetIdx) || targetIdx < 0)
                {
                    parsed = null;
                    error = $"Expected integer index for {propertyType.Name}.";
                    return false;
                }

                if (targetIdx == 0)
                {
                    parsed = null;
                    return true;
                }

                ADBCollection targetCol = session.GetCollection(propertyType);
                DBObject targetObj = targetCol?.EnumerateObjects().FirstOrDefault(x => x.Index == targetIdx);
                if (targetObj == null)
                {
                    parsed = null;
                    error = $"{propertyType.Name} with Index {targetIdx} does not exist.";
                    return false;
                }

                parsed = targetObj;
                return true;
            }

            if (propertyType.IsEnum)
            {
                if (string.IsNullOrEmpty(trimmed))
                {
                    parsed = Activator.CreateInstance(propertyType);
                    return true;
                }

                parsed = Enum.Parse(propertyType, trimmed, ignoreCase: true);
                return true;
            }

            if (propertyType == typeof(string))
            {
                parsed = raw ?? string.Empty;
                return true;
            }

            if (propertyType == typeof(bool))
            {
                if (string.IsNullOrEmpty(trimmed))
                {
                    parsed = false;
                    return true;
                }

                parsed = bool.Parse(trimmed);
                return true;
            }

            if (propertyType == typeof(byte)) { parsed = string.IsNullOrEmpty(trimmed) ? (byte)0 : byte.Parse(trimmed, CultureInfo.InvariantCulture); return true; }
            if (propertyType == typeof(sbyte)) { parsed = string.IsNullOrEmpty(trimmed) ? (sbyte)0 : sbyte.Parse(trimmed, CultureInfo.InvariantCulture); return true; }
            if (propertyType == typeof(short)) { parsed = string.IsNullOrEmpty(trimmed) ? (short)0 : short.Parse(trimmed, CultureInfo.InvariantCulture); return true; }
            if (propertyType == typeof(ushort)) { parsed = string.IsNullOrEmpty(trimmed) ? (ushort)0 : ushort.Parse(trimmed, CultureInfo.InvariantCulture); return true; }
            if (propertyType == typeof(int)) { parsed = string.IsNullOrEmpty(trimmed) ? 0 : int.Parse(trimmed, CultureInfo.InvariantCulture); return true; }
            if (propertyType == typeof(uint)) { parsed = string.IsNullOrEmpty(trimmed) ? 0u : uint.Parse(trimmed, CultureInfo.InvariantCulture); return true; }
            if (propertyType == typeof(long)) { parsed = string.IsNullOrEmpty(trimmed) ? 0L : long.Parse(trimmed, CultureInfo.InvariantCulture); return true; }
            if (propertyType == typeof(ulong)) { parsed = string.IsNullOrEmpty(trimmed) ? 0UL : ulong.Parse(trimmed, CultureInfo.InvariantCulture); return true; }
            if (propertyType == typeof(float)) { parsed = string.IsNullOrEmpty(trimmed) ? 0f : float.Parse(trimmed, CultureInfo.InvariantCulture); return true; }
            if (propertyType == typeof(double)) { parsed = string.IsNullOrEmpty(trimmed) ? 0d : double.Parse(trimmed, CultureInfo.InvariantCulture); return true; }
            if (propertyType == typeof(decimal)) { parsed = string.IsNullOrEmpty(trimmed) ? 0m : decimal.Parse(trimmed, CultureInfo.InvariantCulture); return true; }
            if (propertyType == typeof(char)) { parsed = string.IsNullOrEmpty(raw) ? '\0' : raw[0]; return true; }

            if (propertyType == typeof(DateTime))
            {
                parsed = string.IsNullOrEmpty(trimmed)
                    ? DateTime.MinValue
                    : DateTime.Parse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                return true;
            }

            if (propertyType == typeof(TimeSpan))
            {
                parsed = string.IsNullOrEmpty(trimmed)
                    ? TimeSpan.Zero
                    : TimeSpan.Parse(trimmed, CultureInfo.InvariantCulture);
                return true;
            }

            if (propertyType == typeof(Point))
            {
                if (string.IsNullOrEmpty(trimmed)) { parsed = Point.Empty; return true; }
                string[] parts = trimmed.Split(',', StringSplitOptions.TrimEntries);
                if (parts.Length != 2)
                {
                    parsed = null;
                    error = "Point must be formatted as 'X,Y'.";
                    return false;
                }
                parsed = new Point(int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture));
                return true;
            }

            if (propertyType == typeof(Size))
            {
                if (string.IsNullOrEmpty(trimmed)) { parsed = Size.Empty; return true; }
                string[] parts = trimmed.Split(',', StringSplitOptions.TrimEntries);
                if (parts.Length != 2)
                {
                    parsed = null;
                    error = "Size must be formatted as 'Width,Height'.";
                    return false;
                }
                parsed = new Size(int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture));
                return true;
            }

            if (propertyType == typeof(Color))
            {
                if (string.IsNullOrEmpty(trimmed)) { parsed = Color.Empty; return true; }
                if (trimmed.StartsWith('#'))
                {
                    string hex = trimmed[1..];
                    if (hex.Length == 6) hex = "FF" + hex;
                    if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int argb))
                    {
                        parsed = Color.FromArgb(argb);
                        return true;
                    }
                }
                if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numArgb))
                {
                    parsed = Color.FromArgb(numArgb);
                    return true;
                }
                Color named = Color.FromName(trimmed);
                if (named.IsKnownColor || named.ToArgb() != 0)
                {
                    parsed = named;
                    return true;
                }
                parsed = null;
                error = "Color must be '#AARRGGBB', '#RRGGBB', known color name, or ARGB integer.";
                return false;
            }

            if (propertyType == typeof(int[]))
            {
                if (string.IsNullOrEmpty(trimmed)) { parsed = null; return true; }
                if (trimmed.StartsWith('['))
                {
                    parsed = JsonSerializer.Deserialize<int[]>(trimmed);
                    return true;
                }
                parsed = trimmed.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(s => int.Parse(s, CultureInfo.InvariantCulture))
                    .ToArray();
                return true;
            }

            if (propertyType == typeof(Point[]))
            {
                if (string.IsNullOrEmpty(trimmed)) { parsed = null; return true; }
                int[][] pairs = JsonSerializer.Deserialize<int[][]>(trimmed);
                if (pairs == null) { parsed = null; return true; }
                Point[] pts = new Point[pairs.Length];
                for (int i = 0; i < pairs.Length; i++)
                {
                    if (pairs[i] == null || pairs[i].Length < 2)
                    {
                        parsed = null;
                        error = "Point[] JSON must be [[x,y], ...].";
                        return false;
                    }
                    pts[i] = new Point(pairs[i][0], pairs[i][1]);
                }
                parsed = pts;
                return true;
            }

            if (propertyType == typeof(Stats))
            {
                if (string.IsNullOrEmpty(trimmed)) { parsed = null; return true; }
                Dictionary<string, int> rawDict = JsonSerializer.Deserialize<Dictionary<string, int>>(trimmed);
                Stats stats = new Stats();
                if (rawDict != null)
                {
                    foreach (KeyValuePair<string, int> kv in rawDict)
                    {
                        Stat st = Enum.Parse<Stat>(kv.Key, ignoreCase: true);
                        stats[st] = kv.Value;
                    }
                }
                parsed = stats;
                return true;
            }

            if (propertyType == typeof(byte[]))
            {
                parsed = string.IsNullOrEmpty(trimmed) ? null : Convert.FromBase64String(trimmed);
                return true;
            }

            if (propertyType == typeof(BitArray))
            {
                parsed = null;
                error = "BitArray is edited visually via the Map Viewer.";
                return false;
            }

            parsed = null;
            error = $"Unsupported type {propertyType.Name}.";
            return false;
        }
        catch (Exception ex)
        {
            parsed = null;
            error = $"Invalid value for {propertyType.Name}: {ex.Message}";
            return false;
        }
    }

    public static string DescribeEntity(DBObject entity)
    {
        if (entity == null) return string.Empty;

        switch (entity)
        {
            case ItemInfo item:
                return $"#{item.Index} {item.ItemName}";
            case MonsterInfo mon:
                return $"#{mon.Index} {mon.MonsterName}";
            case MapInfo map:
                return $"#{map.Index} {map.FileName} ({map.Description})";
            case MapRegion reg:
                return $"#{reg.Index} {reg.Map?.FileName}:{reg.RegionType} {reg.Description}".Trim();
            case NPCInfo npc:
                return $"#{npc.Index} {npc.NPCName}";
            case MagicInfo magic:
                return $"#{magic.Index} {magic.Name}";
            case CurrencyInfo cur:
                return $"#{cur.Index} {cur.Name}";
            case QuestInfo quest:
                return $"#{quest.Index} {quest.QuestName}";
            case AccountInfo acc:
                return $"#{acc.Index} {acc.EMailAddress}";
            case CharacterInfo ch:
                return $"#{ch.Index} {ch.CharacterName}";
            case GuildInfo guild:
                return $"#{guild.Index} {guild.GuildName}";
            default:
            {
                PropertyInfo identityProp = entity.GetType()
                    .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .FirstOrDefault(p => p.GetCustomAttribute<IsIdentityAttribute>() != null && p.PropertyType == typeof(string));
                if (identityProp != null)
                {
                    string v = identityProp.GetValue(entity) as string;
                    if (!string.IsNullOrWhiteSpace(v))
                        return $"#{entity.Index} {v}";
                }

                PropertyInfo nameProp = entity.GetType()
                    .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .FirstOrDefault(p => p.PropertyType == typeof(string) &&
                        (p.Name.EndsWith("Name", StringComparison.Ordinal) || p.Name == "Description" || p.Name == "Title"));
                if (nameProp != null)
                {
                    string v = nameProp.GetValue(entity) as string;
                    if (!string.IsNullOrWhiteSpace(v))
                        return $"#{entity.Index} {v}";
                }

                return $"#{entity.Index} {entity.GetType().Name}";
            }
        }
    }
}
