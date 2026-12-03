using TaskFlow.Data.Entities;

namespace TaskFlow.Data.Repositories;

public interface INotificationRepository
{
    /// <summary>All the notifications of a user (the service sorts them).</summary>
    Task<List<Notification>> GetByUserAsync(string userId);
    Task AddAsync(Notification notification);
}
