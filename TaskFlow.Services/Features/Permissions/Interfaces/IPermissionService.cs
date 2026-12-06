using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Permissions.DTOs;
using TaskFlow.Services.Features.Permissions.Policies;

namespace TaskFlow.Services.Features.Permissions.Interfaces;

public interface IPermissionService
{
    /// <summary>The membership of the user, or NotFound (no such workspace) / Unauthorized (not a member).</summary>
    Task<WorkspaceMember> RequireMemberAsync(int workspaceId, string userId);

    /// <summary>Same, and the role must have the permission. Every service calls this FIRST.</summary>
    Task<WorkspaceMember> RequireAsync(int workspaceId, string userId, Permission permission);

    /// <summary>True / false, never throws. For the screens.</summary>
    Task<bool> HasAsync(int workspaceId, string userId, Permission permission);

    /// <summary>Like HasAsync but explains why not.</summary>
    Task<PermissionResultDto> CheckAsync(int workspaceId, string userId, Permission permission);

    // ---- job roles (Employee, Team Leader, Project Manager, CEO, HR)
    Task<JobRole> GetJobRoleAsync(string userId);
    /// <summary>Throws Unauthorized unless the user has one of the job roles.</summary>
    Task<JobRole> RequireJobRoleAsync(string userId, params JobRole[] roles);
    IReadOnlyList<JobRoleDto> GetJobRoles();
}
