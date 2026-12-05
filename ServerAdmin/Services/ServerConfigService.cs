using Library;
using Server.Envir;
using System.Reflection;
using System.Text;

namespace ServerAdmin.Services;

public sealed class ServerConfigService
{
    private readonly AdminOptions _options;

    private static readonly HashSet<string> SensitiveKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        nameof(Config.MasterPassword),
        nameof(Config.SyncKey),
        nameof(Config.EncryptionKey),
        nameof(Config.MailPassword),
        nameof(Config.PostgresConnectionString),
    };

    public ServerConfigService(AdminOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public IReadOnlyList<ConfigSectionDto> LoadConfig(string explicitPath = null)
    {
        string path = string.IsNullOrWhiteSpace(explicitPath) ? _options.ResolveServerIniPath() : Path.GetFullPath(explicitPath);
        Dictionary<string, Dictionary<string, string>> iniValues = ReadIniFile(path);

        List<ConfigSectionDto> result = new List<ConfigSectionDto>();
        foreach (PropertyInfo prop in typeof(Config).GetProperties(BindingFlags.Public | BindingFlags.Static))
        {
            if (prop.GetCustomAttribute<ConfigPropertyIgnore>() != null) continue;
            ConfigSection secAttr = prop.GetCustomAttribute<ConfigSection>();
            if (secAttr == null) continue;

            ConfigSectionDto secDto = result.FirstOrDefault(s => s.Name == secAttr.Section);
            if (secDto == null)
            {
                secDto = new ConfigSectionDto(secAttr.Section, new List<ConfigEntryDto>());
                result.Add(secDto);
            }

            string rawVal = iniValues.TryGetValue(secAttr.Section, out Dictionary<string, string> kv) &&
                            kv.TryGetValue(prop.Name, out string foundVal)
                ? foundVal
                : FormatDefaultConfigValue(prop.GetValue(null));

            ((List<ConfigEntryDto>)secDto.Entries).Add(new ConfigEntryDto(
                Section: secAttr.Section,
                Key: prop.Name,
                Value: rawVal ?? string.Empty,
                ValueType: prop.PropertyType.Name,
                IsSensitive: SensitiveKeys.Contains(prop.Name),
                IsReadOnly: false));
        }

        // Preserve any extra sections/keys present in Server.ini not covered by Config properties
        foreach (KeyValuePair<string, Dictionary<string, string>> secPair in iniValues)
        {
            ConfigSectionDto existingSec = result.FirstOrDefault(s => string.Equals(s.Name, secPair.Key, StringComparison.OrdinalIgnoreCase));
            if (existingSec == null)
            {
                existingSec = new ConfigSectionDto(secPair.Key, new List<ConfigEntryDto>());
                result.Add(existingSec);
            }

            foreach (KeyValuePair<string, string> entry in secPair.Value)
            {
                if (existingSec.Entries.Any(e => string.Equals(e.Key, entry.Key, StringComparison.OrdinalIgnoreCase)))
                    continue;

                ((List<ConfigEntryDto>)existingSec.Entries).Add(new ConfigEntryDto(
                    Section: secPair.Key,
                    Key: entry.Key,
                    Value: entry.Value,
                    ValueType: "String",
                    IsSensitive: SensitiveKeys.Contains(entry.Key),
                    IsReadOnly: false));
            }
        }

        return result;
    }

    public void SaveConfig(IEnumerable<ConfigSectionDto> sections, string explicitPath = null)
    {
        ArgumentNullException.ThrowIfNull(sections);
        string path = string.IsNullOrWhiteSpace(explicitPath) ? _options.ResolveServerIniPath() : Path.GetFullPath(explicitPath);

        string dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        Encoding targetEncoding = DetectFileEncoding(path);

        StringBuilder sb = new StringBuilder();
        bool first = true;
        foreach (ConfigSectionDto section in sections)
        {
            if (!first) sb.AppendLine();
            first = false;

            sb.Append('[').Append(section.Name).AppendLine("]");
            foreach (ConfigEntryDto entry in section.Entries)
            {
                sb.Append(entry.Key).Append('=').AppendLine(EscapeIniValue(entry.Value));
            }
        }

        File.WriteAllText(path, sb.ToString(), targetEncoding);
    }

    private static Dictionary<string, Dictionary<string, string>> ReadIniFile(string path)
    {
        Dictionary<string, Dictionary<string, string>> sections = new(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path)) return sections;

        string currentSection = "General";
        foreach (string rawLine in File.ReadAllLines(path))
        {
            string line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith(';') || line.StartsWith('#'))
                continue;

            if (line.StartsWith('[') && line.EndsWith(']') && line.Length >= 2)
            {
                currentSection = line[1..^1].Trim();
                if (!sections.ContainsKey(currentSection))
                    sections[currentSection] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                continue;
            }

            int eq = line.IndexOf('=');
            if (eq <= 0) continue;

            string key = line[..eq].Trim();
            string val = UnescapeIniValue(line[(eq + 1)..]);

            if (!sections.ContainsKey(currentSection))
                sections[currentSection] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            sections[currentSection][key] = val;
        }

        return sections;
    }

    private static Encoding DetectFileEncoding(string path)
    {
        if (!File.Exists(path)) return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        byte[] bom = File.ReadAllBytes(path);
        if (bom.Length >= 2 && bom[0] == 0xFF && bom[1] == 0xFE)
            return Encoding.Unicode;
        if (bom.Length >= 2 && bom[0] == 0xFE && bom[1] == 0xFF)
            return Encoding.BigEndianUnicode;
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
    }

    private static string FormatDefaultConfigValue(object val)
    {
        return val switch
        {
            null => string.Empty,
            DateTime dt => dt.ToString("MM/dd/yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
            TimeSpan ts => ts.ToString("c", System.Globalization.CultureInfo.InvariantCulture),
            IFormattable fmt => fmt.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
            _ => val.ToString() ?? string.Empty
        };
    }

    private static string EscapeIniValue(string val)
    {
        if (string.IsNullOrEmpty(val)) return string.Empty;
        return val.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
    }

    private static string UnescapeIniValue(string val)
    {
        if (string.IsNullOrEmpty(val)) return string.Empty;
        return val.Replace("\\r", "\r").Replace("\\n", "\n").Replace("\\t", "\t");
    }
}
