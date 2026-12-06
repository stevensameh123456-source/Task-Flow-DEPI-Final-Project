using TaskFlow.Data.Entities;

namespace TaskFlow.Data.Repositories;

public interface IInvitationRepository
{
    Task<Invitation?> GetByTokenAsync(string token);
    /// <summary>The pending invitation of this e-mail in this workspace, if any.</summary>
    Task<Invitation?> FindPendingAsync(int workspaceId, string email);
    Task<List<Invitation>> GetPendingAsync(int workspaceId);
    Task AddAsync(Invitation invitation);
}
