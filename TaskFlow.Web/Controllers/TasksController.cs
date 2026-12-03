namespace TaskFlow.Web.Controllers;

public class TasksController : AppController
{
    private readonly ITaskService _tasks;
    private readonly ITaskWorkflowService _workflow;
    private readonly ITaskApprovalService _approvals;
    private readonly ITeamService _teams;
    private readonly IProjectService _projects;
    private readonly IWorkspaceService _workspaces;
    private readonly ICommentService _comments;
    private readonly IAttachmentService _attachments;
    private readonly ITimeTrackingService _time;
    private readonly IPermissionService _permissions;
    private readonly UserOverviewService _overview;

    public TasksController(ITaskService tasks, ITaskWorkflowService workflow, ITaskApprovalService approvals, ITeamService teams, IProjectService projects, IWorkspaceService workspaces,
                           ICommentService comments, IAttachmentService attachments, ITimeTrackingService time,
                           IPermissionService permissions, UserOverviewService overview)
    {
        _tasks = tasks;
        _workflow = workflow;
        _approvals = approvals;
        _teams = teams;
        _projects = projects;
        _workspaces = workspaces;
        _comments = comments;
        _attachments = attachments;
        _time = time;
        _permissions = permissions;
        _overview = overview;
    }

    /// <summary>/tasks/5 is also the link written inside the notifications.</summary>
    [HttpGet("tasks/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var task = await _tasks.GetAsync(id, UserId);
        var project = await _projects.GetAsync(task.ProjectId, UserId);
        var workspace = await _workspaces.GetAsync(project.WorkspaceId, UserId);

        var vm = new TaskDetailsVM
        {
            Task = task,
            Project = project,
            Workspace = workspace,
            Parent = task.ParentTaskId == null ? null : await _tasks.GetAsync(task.ParentTaskId.Value, UserId),
            Subtasks = await _tasks.GetSubtasksAsync(id, UserId),
            Columns = project.Boards.OrderBy(b => b.Position).FirstOrDefault()?.Columns.OrderBy(c => c.Position).ToList() ?? new List<ColumnDto>(),
            AllowedNext = (await _workflow.GetAllowedNextAsync(id, UserId)).ToList(),
            Time = await _time.GetTaskSummaryAsync(id, UserId),
            Entries = await _time.GetEntriesAsync(id, UserId),
            Running = await _time.GetRunningAsync(UserId),
            Comments = await _comments.GetForTaskAsync(id, UserId),
            Attachments = await _attachments.GetForTaskAsync(id, UserId),
            Teams = await _teams.GetByWorkspaceAsync(workspace.Id, UserId),
            CanEdit = !project.IsArchived && !task.IsArchived && await _permissions.HasAsync(workspace.Id, UserId, Permission.EditTasks),
            CanReview = await _approvals.CanReviewAsync(id, UserId),
            MyRole = workspace.Members.First(m => m.UserId == UserId).Role,
            MyId = UserId
        };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Update(int id, UpdateTaskDto dto)
    {
        await _tasks.UpdateAsync(id, UserId, dto);
        Success("Task updated.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> ChangeStatus(int id, WorkStatus newStatus)
    {
        var result = await _workflow.ChangeStatusAsync(id, UserId, new ChangeStatusDto { NewStatus = newStatus });
        Success($"Status changed to {result.Task.Status}.");
        if (result.AppliedAutomations.Count > 0) Info("Automation: " + string.Join(" • ", result.AppliedAutomations));
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Assign(int id, string? assigneeId)
    {
        await _workflow.AssignAsync(id, UserId, new AssignTaskDto { AssigneeId = assigneeId ?? string.Empty });
        Success("The task was assigned.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Deadline(int id, DateTime? dueDate)
    {
        await _workflow.ChangeDeadlineAsync(id, UserId, new UpdateDeadlineDto { DueDate = dueDate });
        Success(dueDate == null ? "The deadline was removed." : "The deadline was changed.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Archive(int id, bool archived)
    {
        var task = await _tasks.GetAsync(id, UserId);
        await _tasks.SetArchivedAsync(id, UserId, archived);
        if (archived)
        {
            Success("The task was archived.");
            return RedirectToAction("Kanban", "Board", new { id = task.ProjectId });
        }
        Success("The task was restored.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> AddSubtask(int id, CreateTaskDto dto)
    {
        var parent = await _tasks.GetAsync(id, UserId);
        dto.ParentTaskId = id;
        dto.ColumnId = parent.ColumnId;
        dto.TeamId = parent.TeamId;
        await _tasks.CreateAsync(parent.ProjectId, UserId, dto);
        Success("Subtask added.");
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>The search box of the top bar: looks into the tasks of all the projects of the user.</summary>
    [HttpGet]
    public async Task<IActionResult> Search(string? q, WorkStatus? status, TaskPriority? priority, bool onlyMine = false, bool overdue = false)
    {
        var query = (q ?? string.Empty).Trim();
        var vm = new TaskSearchVM { Query = query, Status = status, Priority = priority, OnlyMine = onlyMine, OverdueOnly = overdue };
        if (query.Length >= 2 || status.HasValue || priority.HasValue || onlyMine || overdue)
        {
            foreach (var p in await _overview.ProjectsWithTasksAsync(UserId))
            {
                if (query.Length >= 2 && (p.Project.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    p.Project.Key.Contains(query, StringComparison.OrdinalIgnoreCase)))
                    vm.ProjectMatches.Add(p.Project);

                foreach (var t in p.Tasks)
                {
                    var matchesText = query.Length < 2 || t.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                        (t.Description ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase);
                    var matchesStatus = !status.HasValue || t.Status == status.Value;
                    var matchesPriority = !priority.HasValue || t.Priority == priority.Value;
                    var matchesAssignee = !onlyMine || t.AssigneeId == UserId;
                    var matchesOverdue = !overdue || (t.Status != WorkStatus.Done && t.DueDate.HasValue && t.DueDate.Value.Date < DateTime.UtcNow.Date);
                    if (matchesText && matchesStatus && matchesPriority && matchesAssignee && matchesOverdue)
                        vm.Results.Add((t, p.Project));

                    // Comments are searched within projects the current user can already access.
                    if (query.Length >= 2)
                        foreach (var comment in await _comments.GetForTaskAsync(t.Id, UserId))
                            if (comment.Text.Contains(query, StringComparison.OrdinalIgnoreCase))
                                vm.CommentMatches.Add(new CommentSearchRow(comment, t, p.Project));
                }
            }
            vm.Results = vm.Results.Take(60).ToList();
            vm.ProjectMatches = vm.ProjectMatches.Take(30).ToList();
            vm.CommentMatches = vm.CommentMatches.Take(60).ToList();
        }
        return View(vm);
    }
}
