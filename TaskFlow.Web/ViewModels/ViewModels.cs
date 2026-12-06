namespace TaskFlow.Web.ViewModels;

// ---------------------------------------------------------------- account / dashboard
public class ProfileVM
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public JobRole JobRole { get; set; }
    public DateTime CreatedAt { get; set; }
    public int Workspaces { get; set; }
    public int Projects { get; set; }
    public int AssignedTasks { get; set; }
    public int DoneTasks { get; set; }
    public IReadOnlyList<JobRoleDto> JobRoles { get; set; } = Array.Empty<JobRoleDto>();
}

public record MyTaskRow(TaskResponseDto Task, ProjectResponseDto Project, WorkspaceResponseDto Workspace);

public class DashboardVM
{
    public string FirstName { get; set; } = "";
    public int WorkspacesCount { get; set; }
    public int ProjectsCount { get; set; }
    public int MyTotal { get; set; }
    public int MyOpen { get; set; }
    public int MyDone { get; set; }
    public int MyOverdue { get; set; }
    public Dictionary<WorkStatus, int> MyByStatus { get; set; } = new();
    public List<MyTaskRow> Upcoming { get; set; } = new();
    public List<NotificationResponseDto> Recent { get; set; } = new();
    public List<ProjectWithTasks> Projects { get; set; } = new();
}

// ---------------------------------------------------------------- workspaces
public class WorkspaceCardVM
{
    public WorkspaceResponseDto Workspace { get; set; } = new();
    public int Projects { get; set; }
    public int Teams { get; set; }
    public WorkspaceRole MyRole { get; set; }
}

public class WorkspaceDetailsVM
{
    public WorkspaceResponseDto Workspace { get; set; } = new();
    public List<ProjectResponseDto> Projects { get; set; } = new();
    public List<TeamResponseDto> Teams { get; set; } = new();
    public List<InvitationResponseDto> Pending { get; set; } = new();
    public WorkspaceRole MyRole { get; set; }
    public string MyId { get; set; } = "";
    public bool CanInvite { get; set; }
    public bool CanManageMembers { get; set; }
    public bool CanManageWorkspace { get; set; }
    public bool CanCreateProjects { get; set; }
    public bool CanDelete { get; set; }
}

// ---------------------------------------------------------------- projects
public class ProjectsIndexVM
{
    public List<ProjectWithTasks> Items { get; set; } = new();
    public bool ShowArchived { get; set; }
    public List<WorkspaceResponseDto> Workspaces { get; set; } = new();
}

public class ProjectCreateVM
{
    public int WorkspaceId { get; set; }
    public List<WorkspaceResponseDto> Workspaces { get; set; } = new();
    public CreateProjectDto Input { get; set; } = new();
}

public class ProjectSettingsVM
{
    public ProjectResponseDto Project { get; set; } = new();
    public WorkspaceResponseDto Workspace { get; set; } = new();
    public BoardDto Board { get; set; } = new();
    public Dictionary<int, int> TasksPerColumn { get; set; } = new();
    public bool CanEdit { get; set; }
    public bool CanManageBoards { get; set; }
    public bool CanDelete { get; set; }
}

// ---------------------------------------------------------------- board (kanban)
public class TaskCardVM
{
    public TaskResponseDto Task { get; set; } = new();
    public string ColumnName { get; set; } = "";
    public string? AssigneeName { get; set; }
    public int SubtasksTotal { get; set; }
    public int SubtasksDone { get; set; }
    public bool IsOverdue { get; set; }
    public List<WorkStatus> AllowedNext { get; set; } = new();
}

public class BoardVM
{
    public ProjectResponseDto Project { get; set; } = new();
    public WorkspaceResponseDto Workspace { get; set; } = new();
    public List<ColumnDto> Columns { get; set; } = new();
    public List<TaskCardVM> Cards { get; set; } = new();
    public List<TeamResponseDto> Teams { get; set; } = new();
    public List<ProjectWithTasks> AllProjects { get; set; } = new();
    public bool CanCreate { get; set; }
    public bool CanEdit { get; set; }
    public bool CanUndo { get; set; }
    public bool CanRedo { get; set; }
    public string? UndoText { get; set; }
    public string? RedoText { get; set; }
    public string MyId { get; set; } = "";
}

// ---------------------------------------------------------------- task details
public class TaskDetailsVM
{
    public TaskResponseDto Task { get; set; } = new();
    public ProjectResponseDto Project { get; set; } = new();
    public WorkspaceResponseDto Workspace { get; set; } = new();
    public TaskResponseDto? Parent { get; set; }
    public List<TaskResponseDto> Subtasks { get; set; } = new();
    public List<ColumnDto> Columns { get; set; } = new();
    public List<WorkStatus> AllowedNext { get; set; } = new();
    public EstimateVsActualDto Time { get; set; } = new();
    public List<TimeEntryResponseDto> Entries { get; set; } = new();
    public TimeEntryResponseDto? Running { get; set; }
    public List<CommentResponseDto> Comments { get; set; } = new();
    public List<AttachmentResponseDto> Attachments { get; set; } = new();
    public List<TeamResponseDto> Teams { get; set; } = new();
    public bool CanEdit { get; set; }
    public bool CanReview { get; set; }
    public WorkspaceRole MyRole { get; set; }
    public string MyId { get; set; } = "";

    public string NameOf(string? userId) =>
        userId == null ? "Unassigned" : Workspace.Members.FirstOrDefault(m => m.UserId == userId)?.FullName ?? "Former member";
    public string ColumnName => Columns.FirstOrDefault(c => c.Id == Task.ColumnId)?.Name ?? "-";
}

public record CommentSearchRow(CommentResponseDto Comment, TaskResponseDto Task, ProjectResponseDto Project);

public class TaskSearchVM
{
    public string Query { get; set; } = "";
    public List<(TaskResponseDto Task, ProjectResponseDto Project)> Results { get; set; } = new();
    public List<ProjectResponseDto> ProjectMatches { get; set; } = new();
    public List<CommentSearchRow> CommentMatches { get; set; } = new();
    public WorkStatus? Status { get; set; }
    public TaskPriority? Priority { get; set; }
    public bool OnlyMine { get; set; }
    public bool OverdueOnly { get; set; }
}

// ---------------------------------------------------------------- teams
public class WorkspaceTeamsVM
{
    public WorkspaceResponseDto Workspace { get; set; } = new();
    public List<TeamResponseDto> Teams { get; set; } = new();
    public bool CanManage { get; set; }
}

// ---------------------------------------------------------------- time tracking
public class TimeIndexVM
{
    public TimeEntryResponseDto? Running { get; set; }
    public TaskResponseDto? RunningTask { get; set; }
    public List<MyTaskRow> MyOpenTasks { get; set; } = new();
    public List<ProjectWithTasks> Projects { get; set; } = new();
    public ProjectWithTasks? Selected { get; set; }
    public List<TimesheetEntryDto> Sheet { get; set; } = new();
    public DateTime From { get; set; }
    public DateTime To { get; set; }
}

public class TimerPillVM
{
    public int TaskId { get; set; }
    public string Title { get; set; } = "";
    public DateTime StartedAtUtc { get; set; }
}

// ---------------------------------------------------------------- analytics
public class AnalyticsIndexVM
{
    public List<ProjectWithTasks> Projects { get; set; } = new();
    public List<WorkspaceResponseDto> Workspaces { get; set; } = new();
}

public class AnalyticsProjectVM
{
    public ProjectResponseDto Project { get; set; } = new();
    public WorkspaceResponseDto Workspace { get; set; } = new();
    public AnalyticsResponseDto Data { get; set; } = new();
    public List<ProjectWithTasks> AllProjects { get; set; } = new();
}

public class PerformanceVM
{
    public WorkspaceResponseDto Workspace { get; set; } = new();
    public List<EmployeePerformanceDto> Rows { get; set; } = new();
    public List<WorkspaceResponseDto> Workspaces { get; set; } = new();
}

// ---------------------------------------------------------------- notifications
public class NotificationBellVM
{
    public int Unread { get; set; }
    public List<NotificationResponseDto> Latest { get; set; } = new();
}

public class ActivityRowVM
{
    public long Id { get; set; }
    public string UserName { get; set; } = "";
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public int? EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public int? WorkspaceId { get; set; }
}

public class ActivityIndexVM
{
    public List<ActivityRowVM> Rows { get; set; } = new();
    public List<WorkspaceResponseDto> Workspaces { get; set; } = new();
    public int? WorkspaceId { get; set; }
    public string? ActionName { get; set; }
    public string? UserQuery { get; set; }
    public int? EntityId { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
}

public class GanttRowVM
{
    public TaskResponseDto Task { get; set; } = new();
    public double Left { get; set; }
    public double Width { get; set; }
    public string AssigneeName { get; set; } = "Unassigned";
}

public class GanttVM
{
    public ProjectResponseDto Project { get; set; } = new();
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public List<DateTime> Ticks { get; set; } = new();
    public List<GanttRowVM> Rows { get; set; } = new();
}
