namespace TaskFlow.Web.Controllers;

public class BoardController : AppController
{
    private readonly IProjectService _projects;
    private readonly IWorkspaceService _workspaces;
    private readonly ITaskService _tasks;
    private readonly ITeamService _teams;
    private readonly ITaskWorkflowService _workflow;
    private readonly IPermissionService _permissions;
    private readonly UserOverviewService _overview;

    public BoardController(IProjectService projects, IWorkspaceService workspaces, ITaskService tasks, ITeamService teams,
                           ITaskWorkflowService workflow, IPermissionService permissions, UserOverviewService overview)
    {
        _projects = projects;
        _workspaces = workspaces;
        _tasks = tasks;
        _teams = teams;
        _workflow = workflow;
        _permissions = permissions;
        _overview = overview;
    }

    /// <summary>The Kanban board of a project. Without an id: the newest project of the user.</summary>
    [HttpGet]
    public async Task<IActionResult> Kanban(int? id)
    {
        if (id == null)
        {
            var all = await _overview.ProjectsWithTasksAsync(UserId);
            if (all.Count == 0) return View("NoProject");
            return RedirectToAction(nameof(Kanban), new { id = all.OrderByDescending(p => p.Project.CreatedAt).First().Project.Id });
        }
        return View(await BuildAsync(id.Value, withProjectList: true));
    }

    /// <summary>Only the lanes (used by the browser to refresh the board when somebody else changes a task).</summary>
    [HttpGet]
    public async Task<IActionResult> Lanes(int id) => PartialView("_Lanes", await BuildAsync(id, withProjectList: false));

    // ------------------------------------------------------------------ actions of the board
    [HttpPost]
    public async Task<IActionResult> CreateTask(int projectId, CreateTaskDto dto)
    {
        var task = await _tasks.CreateAsync(projectId, UserId, dto);
        Success($"Task \"{task.Title}\" was created.");
        return RedirectToAction(nameof(Kanban), new { id = projectId });
    }

    /// <summary>Drag and drop: changes the status through the workflow (State pattern + automation rules).</summary>
    [HttpPost]
    public async Task<IActionResult> Move(int taskId, WorkStatus newStatus)
    {
        var result = await _workflow.ChangeStatusAsync(taskId, UserId, new ChangeStatusDto { NewStatus = newStatus });
        return Json(new { ok = true, status = result.Task.Status.ToString(), automations = result.AppliedAutomations });
    }

    [HttpPost]
    public async Task<IActionResult> Undo()
    {
        var result = await _workflow.UndoAsync(UserId);
        return Json(new
        {
            ok = result != null,
            message = result == null ? "There is nothing to undo." : $"Undone: {result.Description}",
            automations = result?.AppliedAutomations ?? Array.Empty<string>()
        });
    }

    [HttpPost]
    public async Task<IActionResult> Redo()
    {
        var result = await _workflow.RedoAsync(UserId);
        return Json(new
        {
            ok = result != null,
            message = result == null ? "There is nothing to redo." : $"Redone: {result.Description}",
            automations = result?.AppliedAutomations ?? Array.Empty<string>()
        });
    }

    // ------------------------------------------------------------------ build the view model
    private async Task<BoardVM> BuildAsync(int projectId, bool withProjectList)
    {
        var project = await _projects.GetAsync(projectId, UserId);
        var workspace = await _workspaces.GetAsync(project.WorkspaceId, UserId);
        var columns = project.Boards.OrderBy(b => b.Position).FirstOrDefault()?.Columns.OrderBy(c => c.Position).ToList()
                      ?? new List<ColumnDto>();
        var tasks = await _tasks.GetByProjectAsync(projectId, UserId);
        var names = workspace.Members.ToDictionary(m => m.UserId, m => m.FullName);
        var today = DateTime.UtcNow.Date;

        var cards = tasks.Select(t =>
        {
            var subtasks = tasks.Where(s => s.ParentTaskId == t.Id).ToList();
            return new TaskCardVM
            {
                Task = t,
                ColumnName = columns.FirstOrDefault(c => c.Id == t.ColumnId)?.Name ?? "",
                AssigneeName = t.AssigneeId != null && names.TryGetValue(t.AssigneeId, out var name) ? name : null,
                SubtasksTotal = subtasks.Count,
                SubtasksDone = subtasks.Count(s => s.Status == WorkStatus.Done),
                IsOverdue = t.Status != WorkStatus.Done && t.DueDate != null && t.DueDate.Value.Date < today,
                AllowedNext = t.Status is WorkStatus.Review or WorkStatus.Done ? new List<WorkStatus>() : TaskStateContext.For(t.Status).AllowedNext.Where(s => s != WorkStatus.Done).ToList()
            };
        }).ToList();

        return new BoardVM
        {
            Project = project,
            Workspace = workspace,
            Columns = columns,
            Teams = await _teams.GetByWorkspaceAsync(project.WorkspaceId, UserId),
            Cards = cards,
            MyId = UserId,
            CanCreate = !project.IsArchived && await CanCreateTasksAsync(project.WorkspaceId),
            CanEdit = !project.IsArchived && await _permissions.HasAsync(project.WorkspaceId, UserId, Permission.EditTasks),
            CanUndo = _workflow.CanUndo(UserId),
            CanRedo = _workflow.CanRedo(UserId),
            UndoText = _workflow.NextUndoDescription(UserId),
            RedoText = _workflow.NextRedoDescription(UserId),
            AllProjects = withProjectList ? await _overview.ProjectsWithTasksAsync(UserId) : new List<ProjectWithTasks>()
        };
    }

    private async Task<bool> CanCreateTasksAsync(int workspaceId)
    {
        var member = await _permissions.RequireMemberAsync(workspaceId, UserId);
        if (member.Role is WorkspaceRole.Owner or WorkspaceRole.Admin) return true;
        return await _permissions.GetJobRoleAsync(UserId) == JobRole.TeamLeader;
    }

}
