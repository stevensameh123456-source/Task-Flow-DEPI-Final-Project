namespace TaskFlow.Web.Controllers;

public class AnalyticsController : AppController
{
    private readonly IAnalyticsService _analytics;
    private readonly IProjectService _projects;
    private readonly IWorkspaceService _workspaces;
    private readonly UserOverviewService _overview;

    public AnalyticsController(IAnalyticsService analytics, IProjectService projects, IWorkspaceService workspaces, UserOverviewService overview)
    {
        _analytics = analytics;
        _projects = projects;
        _workspaces = workspaces;
        _overview = overview;
    }

    public async Task<IActionResult> Index() =>
        View(new AnalyticsIndexVM
        {
            Projects = await _overview.ProjectsWithTasksAsync(UserId),
            Workspaces = await _overview.WorkspacesAsync(UserId)
        });

    [HttpGet]
    public async Task<IActionResult> Project(int id, DateTime? from, DateTime? to)
    {
        var project = await _projects.GetAsync(id, UserId);
        return View(new AnalyticsProjectVM
        {
            Project = project,
            Workspace = await _workspaces.GetAsync(project.WorkspaceId, UserId),
            Data = await _analytics.GetProjectAnalyticsAsync(id, UserId, from, to),
            AllProjects = await _overview.ProjectsWithTasksAsync(UserId)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Performance(int? workspaceId)
    {
        var workspaces = await _overview.WorkspacesAsync(UserId);
        var workspace = workspaces.FirstOrDefault(w => w.Id == workspaceId) ?? workspaces.FirstOrDefault()
                        ?? throw new NotFoundException("You are not a member of any workspace yet.");
        return View(new PerformanceVM
        {
            Workspace = workspace,
            Workspaces = workspaces,
            Rows = await _analytics.GetEmployeePerformanceAsync(workspace.Id, UserId)
        });
    }
}
