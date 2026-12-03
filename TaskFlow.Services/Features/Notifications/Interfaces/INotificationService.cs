using TaskFlow.Services.Features.Notifications.DTOs;

namespace TaskFlow.Services.Features.Notifications.Interfaces;

public interface INotificationService
{
    Task NotifyAsync(string userId, string message, string? link = null);
    /// <summary>Newest first.</summary>
    Task<List<NotificationResponseDto>> GetForUserAsync(string userId, bool unreadOnly = false);
    /// <summary>Marks everything as read. Returns how many notifications changed.</summary>
    Task<int> MarkAllReadAsync(string userId);
    /// <summary>Marks one notification as read, but only when it belongs to the signed-in user.</summary>
    Task<bool> MarkReadAsync(string userId, int notificationId);
}
