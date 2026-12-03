using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Features.Permissions.DTOs;
using TaskFlow.Services.Features.Permissions.Interfaces;
using TaskFlow.Services.Features.Permissions.Policies;

namespace TaskFlow.Services.Features.Permissions.Services;

public class PermissionService : IPermissionService
{
    private static readonly IReadOnlyList<JobRoleDto> JobRoles = new List<JobRoleDto>
    {
        new() { Role = JobRole.Employee, Name = "Employee", Description = "Does the work and submits it for review." },
        new() { Role = JobRole.TeamLeader, Name = "Team Leader", Description = "Follows the team and reviews the work of the employees." },
        new() { Role = JobRole.ProjectManager, Name = "Project Manager", Description = "Manages projects and coordinates delivery." },
        new() { Role = JobRole.CEO, Name = "CEO", Description = "Sees the whole company and oversees operations." },
        new() { Role = JobRole.HR, Name = "HR", Description = "Manages employees, leave and performance." }
    };

    private readonly IUnitOfWork _uow;
    private readonly IUserDirectory _users;

    public PermissionService(IUnitOfWork uow, IUserDirectory users)
    {
        _uow = uow;
        _users = users;
    }

    public async Task<WorkspaceMember> RequireMemberAsync(int workspaceId, string userId)
    {
        var workspace = await _uow.Workspaces.GetWithMembersAsync(workspaceId)
                        ?? throw new NotFoundException("Workspace not found.");
        return workspace.Members.FirstOrDefault(m => m.UserId == userId)
               ?? throw new UnauthorizedOperationException("You are not a member of this workspace.");
    }

    public async Task<WorkspaceMember> RequireAsync(int workspaceId, string userId, Permission permission)
    {
        var member = await RequireMemberAsync(workspaceId, userId);
        if (!RolePermissionMatrix.Has(member.Role, permission))
            throw new UnauthorizedOperationException($"Your role ({member.Role}) is not allowed to do this ({permission}).");
        return member;
    }

    public async Task<bool> HasAsync(int workspaceId, string userId, Permission permission) =>
        (await CheckAsync(workspaceId, userId, permission)).Allowed;

    public async Task<PermissionResultDto> CheckAsync(int workspaceId, string userId, Permission permission)
    {
        var workspace = await _uow.Workspaces.GetWithMembersAsync(workspaceId);
        var member = workspace?.Members.FirstOrDefault(m => m.UserId == userId);
        if (member == null)
            return new PermissionResultDto { Allowed = false, Reason = workspace == null ? "Workspace not found." : "You are not a member of this workspace." };

        var allowed = RolePermissionMatrix.Has(member.Role, permission);
        return new PermissionResultDto
        {
            Allowed = allowed, Role = member.Role,
            Reason = allowed ? null : $"Your role ({member.Role}) is not allowed to do this ({permission})."
        };
    }

    public async Task<JobRole> GetJobRoleAsync(string userId) =>
        (await _users.FindByIdAsync(userId) ?? throw new NotFoundException("User not found.")).JobRole;

    public async Task<JobRole> RequireJobRoleAsync(string userId, params JobRole[] roles)
    {
        var role = await GetJobRoleAsync(userId);
        if (!roles.Contains(role))
            throw new UnauthorizedOperationException("This action is for: " + string.Join(", ", roles) + ".");
        return role;
    }

    public IReadOnlyList<JobRoleDto> GetJobRoles() => JobRoles;
}
