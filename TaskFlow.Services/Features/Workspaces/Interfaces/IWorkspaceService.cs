using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Workspaces.DTOs;

namespace TaskFlow.Services.Features.Workspaces.Interfaces;

public interface IWorkspaceService
{
    /// <summary>Creates a workspace; the creator becomes its Owner. A user can own at most 5 workspaces.</summary>
    Task<WorkspaceResponseDto> CreateAsync(string userId, CreateWorkspaceDto dto);
    Task<List<WorkspaceResponseDto>> GetForUserAsync(string userId);
    Task<WorkspaceResponseDto> GetAsync(int workspaceId, string userId);
    Task<WorkspaceResponseDto> UpdateAsync(int workspaceId, string userId, UpdateWorkspaceDto dto);
    /// <summary>Owner only.</summary>
    Task DeleteAsync(int workspaceId, string userId);
    /// <summary>Adds a person who already has an account, right away (no e-mail).</summary>
    Task AddMemberAsync(int workspaceId, string userId, AddWorkspaceMemberDto dto);
    /// <summary>Changes the role of a member. Only roles below your own, never your own role, never Owner.</summary>
    Task ChangeMemberRoleAsync(int workspaceId, string userId, ChangeMemberRoleDto dto);
    /// <summary>Removes a member, or lets a member leave (userId = memberUserId). The owner can do neither.</summary>
    Task RemoveMemberAsync(int workspaceId, string userId, string memberUserId);
}
