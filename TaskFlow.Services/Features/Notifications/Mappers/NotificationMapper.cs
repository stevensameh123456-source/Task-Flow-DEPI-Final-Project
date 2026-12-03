using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Notifications.DTOs;

namespace TaskFlow.Services.Features.Notifications.Mappers;

public static class NotificationMapper
{
    public static NotificationResponseDto ToDto(Notification n) => new()
    {
        Id = n.Id, UserId = n.UserId, Message = n.Message, Link = n.Link, CreatedAt = n.CreatedAt, IsRead = n.IsRead
    };
}
