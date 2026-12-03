using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Features.Permissions.Interfaces;
using TaskFlow.Services.Features.Permissions.Policies;

namespace TaskFlow.Services.Features.Tasks.Services;

/// <summary>"Load this task AND check that this person may do this on it." Every task service starts with it.</summary>
public class TaskAccess
{
    private readonly IUnitOfWork _uow;
    private readonly IPermissionService _permissions;

    public TaskAccess(IUnitOfWork uow, IPermissionService permissions)
    {
        _uow = uow;
        _permissions = permissions;
    }

    public async Task<(TaskItem Item, int WorkspaceId, WorkspaceMember Member)> RequireAsync(int taskId, string userId, Permission permission)
    {
        var workspaceId = await _uow.Tasks.GetWorkspaceIdAsync(taskId) ?? throw new NotFoundException("Task not found.");
        var member = await _permissions.RequireAsync(workspaceId, userId, permission);
        var task = await _uow.Tasks.GetByIdAsync(taskId) ?? throw new NotFoundException("Task not found.");
        return (task, workspaceId, member);
    }
}
