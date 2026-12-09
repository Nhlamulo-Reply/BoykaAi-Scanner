using Microsoft.AspNetCore.SignalR;

namespace Boyka.API.Hubs;

/// <summary>Development live-update hub. User-scoped authorization is added when mobile authentication exists.</summary>
public sealed class SignalsHub : Hub
{
}
