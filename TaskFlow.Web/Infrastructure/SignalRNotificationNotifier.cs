using Microsoft.AspNetCore.SignalR;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Web.Hubs;

namespace TaskFlow.Web.Infrastructure;

/// <summary>Delivers persisted notifications to every active connection owned by the recipient.</summary>
public sealed class SignalRNotificationNotifier : INotificationNotifier
{
    private readonly IHubContext<NotificationHub> _hub;
    private readonly ILogger<SignalRNotificationNotifier> _logger;

    public SignalRNotificationNotifier(IHubContext<NotificationHub> hub, ILogger<SignalRNotificationNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task NotifyAsync(string userId, int notificationId, string message, string? link, DateTime createdAtUtc, int unreadCount)
    {
        try
        {
            await _hub.Clients.User(userId).SendAsync("NotificationReceived", new
            {
                id = notificationId,
                message,
                link,
                createdAtUtc,
                unreadCount
            });
        }
        catch (Exception ex)
        {
            // The notification is already stored. A disconnected client must not roll back the business operation.
            _logger.LogWarning(ex, "Could not push notification {NotificationId} to user {UserId} in real time.", notificationId, userId);
        }
    }

    public async Task UnreadCountChangedAsync(string userId, int unreadCount)
    {
        try
        {
            await _hub.Clients.User(userId).SendAsync("UnreadCountChanged", new { unreadCount });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not update the unread notification count for user {UserId}.", userId);
        }
    }
}
