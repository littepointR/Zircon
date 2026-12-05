using Microsoft.AspNetCore.SignalR;
using ServerAdmin.Hubs;

namespace ServerAdmin.Services;

public sealed class TelemetryBroadcasterService : BackgroundService
{
    private readonly AdminDatabaseService _db;
    private readonly AdminOptions _options;
    private readonly IHubContext<AdminHub> _hub;
    private readonly ILogger<TelemetryBroadcasterService> _logger;
    private volatile ServerTelemetrySnapshot _latest;

    public event Action<ServerTelemetrySnapshot> SnapshotChanged;

    public ServerTelemetrySnapshot LatestSnapshot => _latest;

    public TelemetryBroadcasterService(
        AdminDatabaseService db,
        AdminOptions options,
        IHubContext<AdminHub> hub,
        ILogger<TelemetryBroadcasterService> logger)
    {
        _db = db;
        _options = options;
        _hub = hub;
        _logger = logger;
    }

    public async Task<ServerTelemetrySnapshot> PollNowAsync(CancellationToken ct = default)
    {
        ServerTelemetrySnapshot snapshot = await _db.GetTelemetryAsync(ct).ConfigureAwait(false);
        _latest = snapshot;
        SnapshotChanged?.Invoke(snapshot);
        await _hub.Clients.All.SendAsync(AdminHub.TelemetryUpdatedEvent, snapshot, ct).ConfigureAwait(false);
        return snapshot;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int interval = Math.Clamp(_options.TelemetryPollIntervalMs, 500, 30000);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollNowAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Telemetry poll failed.");
            }

            try
            {
                await Task.Delay(interval, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
