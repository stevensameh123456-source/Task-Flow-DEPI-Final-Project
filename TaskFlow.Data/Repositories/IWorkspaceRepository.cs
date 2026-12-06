using TaskFlow.Data.Entities;

namespace TaskFlow.Data.Repositories;

public interface IWorkspaceRepository
{
    /// <summary>The workspace together with its members.</summary>
    Task<Workspace?> GetWithMembersAsync(int id);
    Task<List<Workspace>> GetForUserAsync(string userId);
    /// <summary>How many workspaces this user owns.</summary>
    Task<int> CountOwnedAsync(string userId);
    Task AddAsync(Workspace workspace);
    void Remove(Workspace workspace);
}
