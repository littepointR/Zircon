namespace ServerAdmin.Services;

public sealed class AdminOptions
{
    public const string SectionName = "Admin";

    public string PostgresConnectionString { get; set; } = string.Empty;
    public string ServerIniPath { get; set; } = @"..\Debug\ServerCore\Server.ini";
    public string MapDirectory { get; set; } = @"..\Debug\Client\Map";
    public string SnapshotOutputPath { get; set; } = @"..\Debug\Client\Data\System.snapshot";
    public string ServerCoreHost { get; set; } = "127.0.0.1";
    public int ServerCorePort { get; set; } = 7000;
    public string ServerCoreMetricsUrl { get; set; } = "http://127.0.0.1:9464/telemetry.json";
    public int TelemetryPollIntervalMs { get; set; } = 2000;

    public string ResolveServerCoreMetricsUrl()
    {
        string envUrl = Environment.GetEnvironmentVariable("ZIRCON_SERVER_METRICS_URL");
        if (!string.IsNullOrWhiteSpace(envUrl))
            return envUrl.Trim();

        return string.IsNullOrWhiteSpace(ServerCoreMetricsUrl)
            ? "http://127.0.0.1:9464/telemetry.json"
            : ServerCoreMetricsUrl.Trim();
    }

    public string ResolveServerIniPath() => ResolveExistingOrDefault(ServerIniPath, @"Debug\ServerCore\Server.ini", expectDirectory: false);

    public string ResolveMapDirectory() => ResolveExistingOrDefault(MapDirectory, @"Debug\Client\Map", expectDirectory: true);

    public string ResolveSnapshotOutputPath()
    {
        string envOverride = Environment.GetEnvironmentVariable("ZIRCON_SNAPSHOT_OUTPUT");
        if (!string.IsNullOrWhiteSpace(envOverride))
            return Path.GetFullPath(envOverride);

        return ResolveExistingOrDefault(SnapshotOutputPath, @"Debug\Client\Data\System.snapshot", expectDirectory: false);
    }

    public string ResolvePostgresConnectionString()
    {
        string envConn = Environment.GetEnvironmentVariable("ZIRCON_POSTGRES_CONNECTION");
        if (!string.IsNullOrWhiteSpace(envConn))
            return envConn.Trim();

        if (!string.IsNullOrWhiteSpace(PostgresConnectionString))
            return PostgresConnectionString.Trim();

        return "Host=127.0.0.1;Port=5432;Database=zircon;Username=zircon;Password=zircon_dev_pass";
    }

    private static string ResolveExistingOrDefault(string configuredPath, string workspaceRelativePath, bool expectDirectory)
    {
        string envIni = workspaceRelativePath.EndsWith("Server.ini", StringComparison.OrdinalIgnoreCase)
            ? Environment.GetEnvironmentVariable("ZIRCON_SERVER_INI")
            : null;

        string candidateInput = !string.IsNullOrWhiteSpace(envIni) ? envIni : configuredPath;
        if (!string.IsNullOrWhiteSpace(candidateInput))
        {
            if (Path.IsPathRooted(candidateInput))
                return Path.GetFullPath(candidateInput);

            string fromCwd = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), candidateInput));
            if (Exists(fromCwd, expectDirectory))
                return fromCwd;
        }

        foreach (string startDir in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            DirectoryInfo dir = new DirectoryInfo(startDir);
            for (int depth = 0; depth < 7 && dir != null; depth++, dir = dir.Parent)
            {
                string probe = Path.Combine(dir.FullName, workspaceRelativePath);
                if (Exists(probe, expectDirectory))
                    return Path.GetFullPath(probe);

                string nestedProbe = Path.Combine(dir.FullName, "Zircon", workspaceRelativePath);
                if (Exists(nestedProbe, expectDirectory))
                    return Path.GetFullPath(nestedProbe);
            }
        }

        if (!string.IsNullOrWhiteSpace(candidateInput))
            return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), candidateInput));

        return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), workspaceRelativePath));
    }

    private static bool Exists(string path, bool isDirectory)
        => isDirectory ? Directory.Exists(path) : File.Exists(path);
}
