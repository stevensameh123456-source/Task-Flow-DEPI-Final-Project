using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace TaskFlow.Web.Hubs;

/// <summary>Authenticated per-user channel for live notification delivery.</summary>
[Authorize]
public sealed class NotificationHub : Hub
{
}
