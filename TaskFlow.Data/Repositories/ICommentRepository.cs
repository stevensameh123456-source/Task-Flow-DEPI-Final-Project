using TaskFlow.Data.Entities;

namespace TaskFlow.Data.Repositories;

public interface ICommentRepository
{
    Task<Comment?> GetByIdAsync(int id);
    /// <summary>The comments of a task, oldest first.</summary>
    Task<List<Comment>> GetByTaskAsync(int taskId);
    Task AddAsync(Comment comment);
    void Remove(Comment comment);
}
