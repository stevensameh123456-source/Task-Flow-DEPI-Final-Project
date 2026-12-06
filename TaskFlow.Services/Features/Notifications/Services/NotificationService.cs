using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Features.Notifications.DTOs;
using TaskFlow.Services.Features.Notifications.Interfaces;
using TaskFlow.Services.Features.Notifications.Mappers;

namespace TaskFlow.Services.Features.Notifications.Services;

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly INotificationNotifier _notifier;

    public NotificationService(IUnitOfWork uow, IClock clock, INotificationNotifier notifier)
    {
        _uow = uow;
        _clock = clock;
        _notifier = notifier;
    }

    public async Task NotifyAsync(string userId, string message, string? link = null)
    {
        message = message?.Trim() ?? string.Empty;
        if (message.Length == 0 || message.Length > 500) throw new BusinessRuleException("The notification must be between 1 and 500 characters.");
        var notification = new Notification { UserId = userId, Message = message, Link = link, CreatedAt = _clock.UtcNow };
        await _uow.Notifications.AddAsync(notification);
        await _uow.SaveChangesAsync();
        var unreadCount = (await _uow.Notifications.GetByUserAsync(userId)).Count(n => !n.IsRead);
        await _notifier.NotifyAsync(userId, notification.Id, notification.Message, notification.Link, notification.CreatedAt, unreadCount);
    }

    public async Task<List<NotificationResponseDto>> GetForUserAsync(string userId, bool unreadOnly = false) =>
        (await _uow.Notifications.GetByUserAsync(userId))
            .Where(n => !unreadOnly || !n.IsRead)
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Select(NotificationMapper.ToDto).ToList();

    public async Task<int> MarkAllReadAsync(string userId)
    {
        var unread = (await _uow.Notifications.GetByUserAsync(userId)).Where(n => !n.IsRead).ToList();
        foreach (var n in unread) n.IsRead = true;
        if (unread.Count > 0) await _uow.SaveChangesAsync();
        await _notifier.UnreadCountChangedAsync(userId, 0);
        return unread.Count;
    }

    public async Task<bool> MarkReadAsync(string userId, int notificationId)
    {
        var notification = (await _uow.Notifications.GetByUserAsync(userId))
            .FirstOrDefault(n => n.Id == notificationId);
        if (notification == null) return false;
        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await _uow.SaveChangesAsync();
            var unreadCount = (await _uow.Notifications.GetByUserAsync(userId)).Count(n => !n.IsRead);
            await _notifier.UnreadCountChangedAsync(userId, unreadCount);
        }
        return true;
    }
}
