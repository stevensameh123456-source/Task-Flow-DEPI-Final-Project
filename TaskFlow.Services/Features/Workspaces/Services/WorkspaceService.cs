using FluentValidation;
using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Permissions.Interfaces;
using TaskFlow.Services.Features.Permissions.Policies;
using TaskFlow.Services.Features.Workspaces.DTOs;
using TaskFlow.Services.Features.Workspaces.Interfaces;
using TaskFlow.Services.Features.Workspaces.Mappers;
using TaskFlow.Services.Features.Workspaces.Policies;

namespace TaskFlow.Services.Features.Workspaces.Services;

public class WorkspaceService : IWorkspaceService
{
    private readonly IUnitOfWork _uow;
    private readonly IPermissionService _permissions;
    private readonly IUserDirectory _users;
    private readonly IAuditLogger _audit;
    private readonly IValidator<CreateWorkspaceDto> _createValidator;
    private readonly IValidator<UpdateWorkspaceDto> _updateValidator;
    private readonly IValidator<AddWorkspaceMemberDto> _addMemberValidator;
    private readonly IValidator<ChangeMemberRoleDto> _changeRoleValidator;

    public WorkspaceService(IUnitOfWork uow, IPermissionService permissions, IUserDirectory users, IAuditLogger audit,
                            IValidator<CreateWorkspaceDto> createValidator, IValidator<UpdateWorkspaceDto> updateValidator,
                            IValidator<AddWorkspaceMemberDto> addMemberValidator, IValidator<ChangeMemberRoleDto> changeRoleValidator)
    {
        _uow = uow;
        _permissions = permissions;
        _users = users;
        _audit = audit;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _addMemberValidator = addMemberValidator;
        _changeRoleValidator = changeRoleValidator;
    }

    public async Task<WorkspaceResponseDto> CreateAsync(string userId, CreateWorkspaceDto dto)
    {
        await _createValidator.EnsureValidAsync(dto);
        if (await _uow.Workspaces.CountOwnedAsync(userId) >= WorkspaceLimits.MaxOwnedWorkspaces)
            throw new BusinessRuleException($"You can own at most {WorkspaceLimits.MaxOwnedWorkspaces} workspaces.");

        var workspace = new Workspace { Name = dto.Name.Trim(), Description = TextHelper.CleanOrNull(dto.Description), OwnerId = userId };
        workspace.Members.Add(new WorkspaceMember { UserId = userId, Role = WorkspaceRole.Owner }); // the creator is the Owner

        await _uow.Workspaces.AddAsync(workspace);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "WorkspaceCreated", nameof(Workspace), workspace.Id, workspace.Name, workspace.Id);
        return await ToResponseAsync(workspace);
    }

    public async Task<List<WorkspaceResponseDto>> GetForUserAsync(string userId)
    {
        var result = new List<WorkspaceResponseDto>();
        foreach (var workspace in await _uow.Workspaces.GetForUserAsync(userId)) result.Add(await ToResponseAsync(workspace));
        return result;
    }

    public async Task<WorkspaceResponseDto> GetAsync(int workspaceId, string userId)
    {
        await _permissions.RequireAsync(workspaceId, userId, Permission.ViewWorkspace);
        return await ToResponseAsync((await _uow.Workspaces.GetWithMembersAsync(workspaceId))!);
    }

    public async Task<WorkspaceResponseDto> UpdateAsync(int workspaceId, string userId, UpdateWorkspaceDto dto)
    {
        await _permissions.RequireAsync(workspaceId, userId, Permission.ManageWorkspace);
        await _updateValidator.EnsureValidAsync(dto);

        var workspace = (await _uow.Workspaces.GetWithMembersAsync(workspaceId))!;
        workspace.Name = dto.Name.Trim();
        workspace.Description = TextHelper.CleanOrNull(dto.Description);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "WorkspaceUpdated", nameof(Workspace), workspaceId, workspace.Name, workspaceId);
        return await ToResponseAsync(workspace);
    }

    public async Task DeleteAsync(int workspaceId, string userId)
    {
        await _permissions.RequireAsync(workspaceId, userId, Permission.DeleteWorkspace);
        var workspace = (await _uow.Workspaces.GetWithMembersAsync(workspaceId))!;
        _uow.Workspaces.Remove(workspace);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "WorkspaceDeleted", nameof(Workspace), workspaceId, workspace.Name);
    }

    public async Task AddMemberAsync(int workspaceId, string userId, AddWorkspaceMemberDto dto)
    {
        await _addMemberValidator.EnsureValidAsync(dto);
        var actor = await _permissions.RequireAsync(workspaceId, userId, Permission.InviteMembers);
        if (!RolePermissionMatrix.CanAssign(actor.Role, dto.Role))
            throw new UnauthorizedOperationException($"You can only give roles below your own role ({actor.Role}).");

        var user = await _users.FindByIdAsync(dto.UserId)
                   ?? throw new NotFoundException("No registered user was found. Send an invitation by e-mail instead.");
        var workspace = (await _uow.Workspaces.GetWithMembersAsync(workspaceId))!;
        if (workspace.Members.Any(m => m.UserId == user.Id))
            throw new BusinessRuleException("This person is already a member of the workspace.");
        if (workspace.Members.Count >= WorkspaceLimits.MaxMembers)
            throw new BusinessRuleException($"A workspace can have at most {WorkspaceLimits.MaxMembers} members.");

        workspace.Members.Add(new WorkspaceMember { WorkspaceId = workspaceId, UserId = user.Id, Role = dto.Role });
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "MemberAdded", nameof(WorkspaceMember), null, $"{user.FullName} as {dto.Role}", workspaceId);
    }

    public async Task ChangeMemberRoleAsync(int workspaceId, string userId, ChangeMemberRoleDto dto)
    {
        await _changeRoleValidator.EnsureValidAsync(dto);
        var actor = await _permissions.RequireAsync(workspaceId, userId, Permission.ManageMembers);
        if (userId == dto.UserId) throw new BusinessRuleException("You cannot change your own role.");

        var workspace = (await _uow.Workspaces.GetWithMembersAsync(workspaceId))!;
        var target = workspace.Members.FirstOrDefault(m => m.UserId == dto.UserId)
                     ?? throw new BusinessRuleException("This person is not a member of the workspace.");

        if (!RolePermissionMatrix.CanManage(actor.Role, target.Role))
            throw new UnauthorizedOperationException("You can only change the role of people below your own role.");
        if (!RolePermissionMatrix.CanAssign(actor.Role, dto.Role))
            throw new UnauthorizedOperationException($"You can only give roles below your own role ({actor.Role}).");

        var old = target.Role;
        target.Role = dto.Role;
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "MemberRoleChanged", nameof(WorkspaceMember), target.Id, $"{old} -> {dto.Role}", workspaceId);
    }

    public async Task RemoveMemberAsync(int workspaceId, string userId, string memberUserId)
    {
        var actor = await _permissions.RequireMemberAsync(workspaceId, userId);
        var workspace = (await _uow.Workspaces.GetWithMembersAsync(workspaceId))!;
        var target = workspace.Members.FirstOrDefault(m => m.UserId == memberUserId)
                     ?? throw new BusinessRuleException("This person is not a member of the workspace.");

        if (target.Role == WorkspaceRole.Owner)
            throw new BusinessRuleException("The owner cannot be removed and cannot leave. Delete the workspace instead.");

        if (userId != memberUserId) // removing somebody else needs the permission AND a higher role
        {
            await _permissions.RequireAsync(workspaceId, userId, Permission.ManageMembers);
            if (!RolePermissionMatrix.CanManage(actor.Role, target.Role))
                throw new UnauthorizedOperationException("You can only remove people below your own role.");
        }

        workspace.Members.Remove(target);
        foreach (var team in await _uow.Teams.GetByWorkspaceAsync(workspaceId)) // leaves its teams too
            team.Members.RemoveAll(m => m.UserId == memberUserId);

        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, userId == memberUserId ? "MemberLeft" : "MemberRemoved", nameof(WorkspaceMember), target.Id, memberUserId, workspaceId);
    }

    private async Task<WorkspaceResponseDto> ToResponseAsync(Workspace workspace) =>
        WorkspaceMapper.ToDto(workspace, await _users.NamesAsync(workspace.Members.Select(m => m.UserId)));
}
