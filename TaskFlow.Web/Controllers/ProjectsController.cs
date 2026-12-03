namespace TaskFlow.Web.Controllers;

public class ProjectsController : AppController
{
    private readonly IProjectService _projects;
    private readonly IWorkspaceService _workspaces;
    private readonly IBoardService _boards;
    private readonly ITaskService _tasks;
    private readonly IPermissionService _permissions;
    private readonly UserOverviewService _overview;

    public ProjectsController(IProjectService projects, IWorkspaceService workspaces, IBoardService boards,
                              ITaskService tasks, IPermissionService permissions, UserOverviewService overview)
    {
        _projects = projects;
        _workspaces = workspaces;
        _boards = boards;
        _tasks = tasks;
        _permissions = permissions;
        _overview = overview;
    }

    public async Task<IActionResult> Index(bool archived = false)
    {
        return View(new ProjectsIndexVM
        {
            ShowArchived = archived,
            Items = await _overview.ProjectsWithTasksAsync(UserId, includeArchived: archived),
            Workspaces = await _overview.WorkspacesAsync(UserId)
        });
    }

    // ------------------------------------------------------------------ create
    [HttpGet]
    public async Task<IActionResult> Create(int? workspaceId)
    {
        var vm = await BuildCreateVmAsync(workspaceId, new CreateProjectDto());
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(int workspaceId, CreateProjectDto input)
    {
        try
        {
            var project = await _projects.CreateAsync(workspaceId, UserId, input);
            Success($"Project \"{project.Name}\" was created with a ready board.");
            return RedirectToAction("Kanban", "Board", new { id = project.Id });
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await BuildCreateVmAsync(workspaceId, input));
        }
    }

    private async Task<ProjectCreateVM> BuildCreateVmAsync(int? workspaceId, CreateProjectDto input)
    {
        var allowed = new List<WorkspaceResponseDto>();
        foreach (var w in await _overview.WorkspacesAsync(UserId))
            if (await _permissions.HasAsync(w.Id, UserId, Permission.CreateProjects)) allowed.Add(w);

        if (allowed.Count == 0)
            throw new BusinessRuleException("You need to be an Admin or the Owner of a workspace to create projects. Create your own workspace first.");

        return new ProjectCreateVM
        {
            WorkspaceId = workspaceId != null && allowed.Any(w => w.Id == workspaceId) ? workspaceId.Value : allowed[0].Id,
            Workspaces = allowed,
            Input = input
        };
    }

    // ------------------------------------------------------------------ settings (details + board columns)
    [HttpGet]
    public async Task<IActionResult> Settings(int id)
    {
        var project = await _projects.GetAsync(id, UserId);
        var board = await _boards.GetBoardAsync(id, UserId);
        var tasks = await _tasks.GetByProjectAsync(id, UserId);

        return View(new ProjectSettingsVM
        {
            Project = project,
            Workspace = await _workspaces.GetAsync(project.WorkspaceId, UserId),
            Board = board,
            TasksPerColumn = tasks.GroupBy(t => t.ColumnId).ToDictionary(g => g.Key, g => g.Count()),
            CanEdit = await _permissions.HasAsync(project.WorkspaceId, UserId, Permission.EditProjects),
            CanManageBoards = await _permissions.HasAsync(project.WorkspaceId, UserId, Permission.ManageBoards),
            CanDelete = await _permissions.HasAsync(project.WorkspaceId, UserId, Permission.DeleteProjects)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Update(int id, UpdateProjectDto dto)
    {
        await _projects.UpdateAsync(id, UserId, dto);
        Success("Project updated.");
        return RedirectToAction(nameof(Settings), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Archive(int id, bool archived)
    {
        await _projects.SetArchivedAsync(id, UserId, archived);
        Success(archived ? "The project was archived. It is now read-only." : "The project was restored.");
        return RedirectToAction(nameof(Settings), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var project = await _projects.GetAsync(id, UserId);
        await _projects.DeleteAsync(id, UserId);
        Success($"Project \"{project.Name}\" was deleted with all its tasks.");
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------------ board columns
    [HttpPost]
    public async Task<IActionResult> AddColumn(int id, CreateColumnDto dto)
    {
        await _boards.AddColumnAsync(id, UserId, dto);
        Success("Column added.");
        return RedirectToAction(nameof(Settings), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> RenameColumn(int id, int columnId, string? name, int? wipLimit, bool clearWipLimit = false)
    {
        await _boards.UpdateColumnAsync(id, columnId, UserId, new UpdateColumnDto { Name = name, WipLimit = wipLimit, ClearWipLimit = clearWipLimit });
        Success("Column settings saved.");
        return RedirectToAction(nameof(Settings), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> MoveColumn(int id, int columnId, int position)
    {
        await _boards.UpdateColumnAsync(id, columnId, UserId, new UpdateColumnDto { Position = position });
        return RedirectToAction(nameof(Settings), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteColumn(int id, int columnId)
    {
        await _boards.DeleteColumnAsync(id, columnId, UserId);
        Success("Column deleted.");
        return RedirectToAction(nameof(Settings), new { id });
    }
}
