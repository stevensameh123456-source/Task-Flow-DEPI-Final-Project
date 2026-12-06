using FluentValidation;
using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Permissions.Interfaces;
using TaskFlow.Services.Features.Permissions.Policies;
using TaskFlow.Services.Features.Projects.DTOs;
using TaskFlow.Services.Features.Projects.Interfaces;
using TaskFlow.Services.Features.Projects.Mappers;
using TaskFlow.Services.Features.Projects.Policies;

namespace TaskFlow.Services.Features.Projects.Services;

public class ProjectService : IProjectService
{
    public const int MaxProjectsPerWorkspace = ProjectLimits.MaxProjectsPerWorkspace;

    private readonly IUnitOfWork _uow;
    private readonly IPermissionService _permissions;
    private readonly ProjectAccess _access;
    private readonly IAuditLogger _audit;
    private readonly IValidator<CreateProjectDto> _createValidator;
    private readonly IValidator<UpdateProjectDto> _updateValidator;

    public ProjectService(IUnitOfWork uow, IPermissionService permissions, ProjectAccess access, IAuditLogger audit,
                          IValidator<CreateProjectDto> createValidator, IValidator<UpdateProjectDto> updateValidator)
    {
        _uow = uow;
        _permissions = permissions;
        _access = access;
        _audit = audit;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<ProjectResponseDto> CreateAsync(int workspaceId, string userId, CreateProjectDto dto)
    {
        await _permissions.RequireAsync(workspaceId, userId, Permission.CreateProjects);
        await _createValidator.EnsureValidAsync(dto);

        var key = dto.Key.Trim().ToUpperInvariant();
        if (await _uow.Projects.KeyExistsAsync(workspaceId, key))
            throw new BusinessRuleException($"The key {key} is already used by another project in this workspace.");
        if (await _uow.Projects.CountAsync(workspaceId) >= ProjectLimits.MaxProjectsPerWorkspace)
            throw new BusinessRuleException($"A workspace can have at most {ProjectLimits.MaxProjectsPerWorkspace} projects.");

        var board = new Board { Name = "Main Board", Position = 0 };
        var names = ProjectTemplates.ColumnNames(dto.Template);
        for (var i = 0; i < names.Count; i++) board.Columns.Add(new Column { Name = names[i], Position = i });

        var project = new Project
        {
            WorkspaceId = workspaceId, Name = dto.Name.Trim(), Key = key, Description = TextHelper.CleanOrNull(dto.Description),
            Template = dto.Template, CreatedById = userId
        };
        project.Boards.Add(board);

        await _uow.Projects.AddAsync(project);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "ProjectCreated", nameof(Project), project.Id, $"{project.Name} ({dto.Template})", workspaceId);
        return ProjectMapper.ToDto(project);
    }

    public async Task<List<ProjectResponseDto>> GetByWorkspaceAsync(int workspaceId, string userId, bool includeArchived = false)
    {
        await _permissions.RequireAsync(workspaceId, userId, Permission.ViewProjects);
        var projects = await _uow.Projects.GetByWorkspaceAsync(workspaceId);
        return projects.Where(p => includeArchived || !p.IsArchived).OrderBy(p => p.Name).Select(ProjectMapper.ToDto).ToList();
    }

    public async Task<ProjectResponseDto> GetAsync(int projectId, string userId) =>
        ProjectMapper.ToDto(await _access.LoadAsync(projectId, userId, Permission.ViewProjects, allowArchived: true));

    public async Task<ProjectResponseDto> UpdateAsync(int projectId, string userId, UpdateProjectDto dto)
    {
        var project = await _access.LoadAsync(projectId, userId, Permission.EditProjects);
        await _updateValidator.EnsureValidAsync(dto);

        project.Name = dto.Name.Trim();
        project.Description = TextHelper.CleanOrNull(dto.Description);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "ProjectUpdated", nameof(Project), projectId, project.Name, project.WorkspaceId);
        return ProjectMapper.ToDto(project);
    }

    public async Task SetArchivedAsync(int projectId, string userId, bool archived)
    {
        var project = await _access.LoadAsync(projectId, userId, Permission.EditProjects, allowArchived: true);
        project.IsArchived = archived;
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, archived ? "ProjectArchived" : "ProjectRestored", nameof(Project), projectId, project.Name, project.WorkspaceId);
    }

    public async Task DeleteAsync(int projectId, string userId)
    {
        var project = await _access.LoadAsync(projectId, userId, Permission.DeleteProjects, allowArchived: true);
        _uow.Projects.Remove(project);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "ProjectDeleted", nameof(Project), projectId, project.Name, project.WorkspaceId);
    }
}
