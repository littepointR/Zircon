using Microsoft.AspNetCore.SignalR;
using ServerAdmin.Services;

namespace ServerAdmin.Hubs;

public sealed class AdminHub : Hub
{
    public const string TelemetryUpdatedEvent = "TelemetryUpdated";

    private readonly TelemetryBroadcasterService _telemetry;

    public AdminHub(TelemetryBroadcasterService telemetry)
    {
        _telemetry = telemetry;
    }

    public async Task RequestSnapshot()
    {
        ServerTelemetrySnapshot latest = _telemetry.LatestSnapshot;
        if (latest != null)
            await Clients.Caller.SendAsync(TelemetryUpdatedEvent, latest).ConfigureAwait(false);
    }
}
