namespace TaskFlow.Services.Common.Abstractions;

/// <summary>Application-layer port for delivering a persisted notification to a connected user.</summary>
public interface INotificationNotifier
{
    Task NotifyAsync(string userId, int notificationId, string message, string? link, DateTime createdAtUtc, int unreadCount);
    Task UnreadCountChangedAsync(string userId, int unreadCount);
}

public sealed class NullNotificationNotifier : INotificationNotifier
{
    public Task NotifyAsync(string userId, int notificationId, string message, string? link, DateTime createdAtUtc, int unreadCount) => Task.CompletedTask;
    public Task UnreadCountChangedAsync(string userId, int unreadCount) => Task.CompletedTask;
}
