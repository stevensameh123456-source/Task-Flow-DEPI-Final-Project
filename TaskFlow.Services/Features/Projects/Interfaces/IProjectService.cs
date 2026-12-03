using TaskFlow.Services.Features.Projects.DTOs;

namespace TaskFlow.Services.Features.Projects.Interfaces;

public interface IProjectService
{
    /// <summary>Creates a project with ONE board whose columns come from the template.</summary>
    Task<ProjectResponseDto> CreateAsync(int workspaceId, string userId, CreateProjectDto dto);
    Task<List<ProjectResponseDto>> GetByWorkspaceAsync(int workspaceId, string userId, bool includeArchived = false);
    Task<ProjectResponseDto> GetAsync(int projectId, string userId);
    Task<ProjectResponseDto> UpdateAsync(int projectId, string userId, UpdateProjectDto dto);
    Task SetArchivedAsync(int projectId, string userId, bool archived);
    /// <summary>Owner only.</summary>
    Task DeleteAsync(int projectId, string userId);
}
