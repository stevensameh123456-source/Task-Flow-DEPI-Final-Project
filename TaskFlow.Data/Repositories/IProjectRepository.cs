using TaskFlow.Data.Entities;

namespace TaskFlow.Data.Repositories;

public interface IProjectRepository
{
    /// <summary>The project with its boards and their columns.</summary>
    Task<Project?> GetWithBoardsAsync(int id);
    Task<List<Project>> GetByWorkspaceAsync(int workspaceId);
    Task<bool> KeyExistsAsync(int workspaceId, string key);
    Task<int> CountAsync(int workspaceId);
    Task AddAsync(Project project);
    void Remove(Project project);
}
