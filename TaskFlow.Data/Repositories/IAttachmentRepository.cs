using TaskFlow.Data.Entities;

namespace TaskFlow.Data.Repositories;

public interface IAttachmentRepository
{
    Task<Attachment?> GetByIdAsync(int id);
    Task<List<Attachment>> GetByTaskAsync(int taskId);
    Task AddAsync(Attachment attachment);
    void Remove(Attachment attachment);
}
