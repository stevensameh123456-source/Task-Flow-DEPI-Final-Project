using TaskFlow.Services.Features.Projects.DTOs;
using TaskFlow.Services.Features.Projects.Interfaces;
using TaskFlow.Services.Features.Tasks.DTOs;
using TaskFlow.Services.Features.Tasks.Interfaces;
using TaskFlow.Services.Features.Workspaces.DTOs;
using TaskFlow.Services.Features.Workspaces.Interfaces;

namespace TaskFlow.Web.Infrastructure;

public record ProjectWithTasks(ProjectResponseDto Project, WorkspaceResponseDto Workspace, List<TaskResponseDto> Tasks)
{
    public int Total => Tasks.Count;
    public int Done => Tasks.Count(t => t.Status == TaskFlow.Data.Entities.WorkStatus.Done);
    public int Percent => Total == 0 ? 0 : (int)Math.Round(Done * 100.0 / Total);
}

/// <summary>Collects "everything this user can see" (workspaces, projects, tasks) for the dashboard, the pickers and the search.</summary>
public class UserOverviewService
{
    private readonly IWorkspaceService _workspaces;
    private readonly IProjectService _projects;
    private readonly ITaskService _tasks;

    public UserOverviewService(IWorkspaceService workspaces, IProjectService projects, ITaskService tasks)
    {
        _workspaces = workspaces;
        _projects = projects;
        _tasks = tasks;
    }

    public Task<List<WorkspaceResponseDto>> WorkspacesAsync(string userId) => _workspaces.GetForUserAsync(userId);

    public async Task<List<ProjectWithTasks>> ProjectsWithTasksAsync(string userId, bool includeArchived = false)
    {
        var result = new List<ProjectWithTasks>();
        foreach (var workspace in await _workspaces.GetForUserAsync(userId))
        {
            foreach (var project in await _projects.GetByWorkspaceAsync(workspace.Id, userId, includeArchived))
            {
                var tasks = await _tasks.GetByProjectAsync(project.Id, userId);
                result.Add(new ProjectWithTasks(project, workspace, tasks));
            }
        }
        return result;
    }
}
