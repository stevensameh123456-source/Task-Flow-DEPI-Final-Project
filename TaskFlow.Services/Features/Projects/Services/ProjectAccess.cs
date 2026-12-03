using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Features.Permissions.Interfaces;
using TaskFlow.Services.Features.Permissions.Policies;

namespace TaskFlow.Services.Features.Projects.Services;

/// <summary>"Load this project AND check that this person may do this on it." The project and board services start with it.</summary>
public class ProjectAccess
{
    private readonly IUnitOfWork _uow;
    private readonly IPermissionService _permissions;

    public ProjectAccess(IUnitOfWork uow, IPermissionService permissions)
    {
        _uow = uow;
        _permissions = permissions;
    }

    /// <summary>An archived project is read only unless <paramref name="allowArchived"/> is true.</summary>
    public async Task<Project> LoadAsync(int projectId, string userId, Permission permission, bool allowArchived = false)
    {
        var project = await _uow.Projects.GetWithBoardsAsync(projectId) ?? throw new NotFoundException("Project not found.");
        await _permissions.RequireAsync(project.WorkspaceId, userId, permission);
        if (project.IsArchived && !allowArchived) throw new BusinessRuleException("This project is archived. Restore it before changing it.");
        return project;
    }
}
