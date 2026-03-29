using Microsoft.AspNetCore.SignalR;

namespace A320Monitor.Web.Hubs;

public sealed class TelemetryHub : Hub
{
    public async Task Subscribe()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "telemetry");
    }

    public async Task Unsubscribe()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "telemetry");
    }
}
