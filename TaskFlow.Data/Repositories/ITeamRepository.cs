using TaskFlow.Data.Entities;

namespace TaskFlow.Data.Repositories;

public interface ITeamRepository
{
    Task<Team?> GetWithMembersAsync(int id);
    Task<List<Team>> GetByWorkspaceAsync(int workspaceId);
    Task<bool> NameExistsAsync(int workspaceId, string name);
    Task AddAsync(Team team);
    void Remove(Team team);
}
