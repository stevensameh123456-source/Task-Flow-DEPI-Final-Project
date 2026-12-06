using FluentValidation;
using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Notifications.Interfaces;
using TaskFlow.Services.Features.Permissions.Policies;
using TaskFlow.Services.Features.Permissions.Interfaces;
using TaskFlow.Services.Features.Projects.Services;
using TaskFlow.Services.Features.Tasks.DTOs;
using TaskFlow.Services.Features.Tasks.Interfaces;
using TaskFlow.Services.Features.Tasks.Mappers;
using TaskFlow.Services.Features.Tasks.Policies;

namespace TaskFlow.Services.Features.Tasks.Services;

public class TaskService : ITaskService
{
    private readonly IUnitOfWork _uow;
    private readonly IUserDirectory _users;
    private readonly ProjectAccess _projects;
    private readonly IPermissionService _permissions;
    private readonly TaskAccess _access;
    private readonly IClock _clock;
    private readonly IAuditLogger _audit;
    private readonly INotificationService _notifications;
    private readonly ITaskChangeNotifier _notifier;
    private readonly IValidator<CreateTaskDto> _createValidator;
    private readonly IValidator<UpdateTaskDto> _updateValidator;

    public TaskService(IUnitOfWork uow, IUserDirectory users, ProjectAccess projects, TaskAccess access, IPermissionService permissions, IClock clock, IAuditLogger audit,
                       INotificationService notifications, ITaskChangeNotifier notifier,
                       IValidator<CreateTaskDto> createValidator, IValidator<UpdateTaskDto> updateValidator)
    {
        _uow = uow;
        _users = users;
        _projects = projects;
        _permissions = permissions;
        _access = access;
        _clock = clock;
        _audit = audit;
        _notifications = notifications;
        _notifier = notifier;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<TaskResponseDto> CreateAsync(int projectId, string userId, CreateTaskDto dto)
    {
        var project = await _projects.LoadAsync(projectId, userId, Permission.ViewProjects); // also refuses an archived project
        var workspaceMember = await _permissions.RequireMemberAsync(project.WorkspaceId, userId);
        var jobRole = await _permissions.GetJobRoleAsync(userId);
        var canCreateTask = workspaceMember.Role is WorkspaceRole.Owner or WorkspaceRole.Admin || jobRole == JobRole.TeamLeader;
        if (!canCreateTask)
            throw new UnauthorizedOperationException("Only a Team Leader or a Workspace Admin/Owner can create tasks.");
        await _createValidator.EnsureValidAsync(dto);

        var board = project.Boards.OrderBy(b => b.Position).FirstOrDefault()
                    ?? throw new NotFoundException("The project has no board.");
        var column = dto.ColumnId == null
            ? board.Columns.OrderBy(c => c.Position).FirstOrDefault()
            : board.Columns.FirstOrDefault(c => c.Id == dto.ColumnId.Value);
        if (column == null) throw new BusinessRuleException("Choose a valid column of this project's board.");

        var teamId = dto.TeamId ?? throw new BusinessRuleException("Choose the team responsible for this task.");
        var team = await _uow.Teams.GetWithMembersAsync(teamId);
        if (team == null || team.WorkspaceId != project.WorkspaceId)
            throw new BusinessRuleException("Choose a team belonging to this workspace.");
        var teamLead = team.Members.FirstOrDefault(m => m.IsLead);
        var teamLeadUser = teamLead == null ? null : await _users.FindByIdAsync(teamLead.UserId);
        var workspaceForTeam = await _uow.Workspaces.GetWithMembersAsync(project.WorkspaceId);
        var leadWorkspaceMember = teamLead == null ? null : workspaceForTeam?.Members.FirstOrDefault(m => m.UserId == teamLead.UserId);
        if (teamLead == null || teamLeadUser?.JobRole != JobRole.TeamLeader || leadWorkspaceMember == null || leadWorkspaceMember.Role < WorkspaceRole.Member)
            throw new BusinessRuleException("The selected team must have a designated, active Team Leader who is a Member of this workspace.");

        var assigneeId = string.IsNullOrWhiteSpace(dto.AssigneeId) ? null : dto.AssigneeId;
        if (assigneeId != null)
        {
            await EnsureCanBeAssignedAsync(project.WorkspaceId, assigneeId);
            if (!team.Members.Any(m => m.UserId == assigneeId))
                throw new BusinessRuleException("The assignee must belong to the selected team.");
            if (teamLead.UserId == assigneeId)
                throw new BusinessRuleException("The Team Leader cannot be assigned a task that they must approve. Assign another team member.");
        }

        if (dto.ParentTaskId != null)
        {
            var parent = await _uow.Tasks.GetByIdAsync(dto.ParentTaskId.Value);
            if (parent == null || parent.ProjectId != projectId) throw new BusinessRuleException("The parent task must be in the same project.");
            if (parent.ParentTaskId != null) throw new BusinessRuleException("A subtask cannot have its own subtasks.");
            if (parent.IsArchived) throw new BusinessRuleException("You cannot add a subtask to an archived task.");
            if (parent.Status is WorkStatus.Review or WorkStatus.Done) throw new BusinessRuleException("You cannot add a subtask while the parent task is under review or completed.");
        }

        var task = new TaskItem
        {
            ProjectId = projectId,
            TeamId = teamId,
            ColumnId = column.Id,
            Title = dto.Title.Trim(),
            Description = TextHelper.CleanOrNull(dto.Description),
            Status = WorkStatus.ToDo,
            Priority = dto.Priority,
            Swimlane = string.IsNullOrWhiteSpace(dto.Swimlane) ? null : dto.Swimlane.Trim(),
            AssigneeId = assigneeId,
            CreatedById = userId,
            CreatedAt = _clock.UtcNow,
            StartDate = dto.StartDate,
            DueDate = dto.DueDate,
            EstimatedMinutes = dto.EstimatedMinutes,
            ParentTaskId = dto.ParentTaskId
        };
        TaskDeadlinePolicy.Ensure(task, dto.DueDate);

        await _uow.Tasks.AddAsync(task);
        await _uow.SaveChangesAsync();

        if (assigneeId != null && assigneeId != userId)
            await _notifications.NotifyAsync(assigneeId, $"You were assigned the task \"{task.Title}\".", $"/tasks/{task.Id}");
        await _notifier.NotifyAsync(new TaskChangedEvent(project.WorkspaceId, projectId, task.Id, "TaskCreated", userId, task.Title));
        await _audit.LogAsync(userId, "TaskCreated", nameof(TaskItem), task.Id, task.Title, project.WorkspaceId);
        return TaskMapper.ToDto(task);
    }

    public async Task UpdateScheduleAsync(int taskId, string userId, DateTime startDate, DateTime dueDate)
    {
        var (task, workspaceId, _) = await _access.RequireAsync(taskId, userId, Permission.EditTasks);
        await _projects.LoadAsync(task.ProjectId, userId, Permission.EditTasks); // also rejects archived projects
        if (task.IsArchived || task.Status == WorkStatus.Done)
            throw new BusinessRuleException("Archived or completed tasks cannot be rescheduled.");
        if (dueDate.Date < startDate.Date)
            throw new BusinessRuleException("The end date cannot be before the start date.");
        var oldStart = task.StartDate;
        var oldDue = task.DueDate;
        task.StartDate = startDate.Date;
        task.DueDate = dueDate.Date;
        await _uow.SaveChangesAsync();
        await _notifier.NotifyAsync(new TaskChangedEvent(workspaceId, task.ProjectId, task.Id, "TaskRescheduled", userId, task.Title));
        await _audit.LogAsync(userId, "TaskRescheduled", nameof(TaskItem), task.Id,
            $"Start: {oldStart:yyyy-MM-dd} -> {task.StartDate:yyyy-MM-dd}; Due: {oldDue:yyyy-MM-dd} -> {task.DueDate:yyyy-MM-dd}", workspaceId);
    }

    public async Task<TaskResponseDto> GetAsync(int taskId, string userId)
    {
        var (task, _, _) = await _access.RequireAsync(taskId, userId, Permission.ViewProjects);
        return TaskMapper.ToDto(task);
    }

    public async Task<List<TaskResponseDto>> GetByProjectAsync(int projectId, string userId, bool includeArchived = false)
    {
        await _projects.LoadAsync(projectId, userId, Permission.ViewProjects, allowArchived: true);
        var tasks = await _uow.Tasks.GetByProjectAsync(projectId);
        return tasks.Where(t => includeArchived || !t.IsArchived).Select(TaskMapper.ToDto).ToList();
    }

    public async Task<List<TaskResponseDto>> GetSubtasksAsync(int taskId, string userId)
    {
        await _access.RequireAsync(taskId, userId, Permission.ViewProjects);
        var subtasks = await _uow.Tasks.GetSubtasksAsync(taskId);
        return subtasks.Where(t => !t.IsArchived).Select(TaskMapper.ToDto).ToList();
    }

    public async Task<TaskResponseDto> UpdateAsync(int taskId, string userId, UpdateTaskDto dto)
    {
        var (task, workspaceId, _) = await _access.RequireAsync(taskId, userId, Permission.EditTasks);
        if (task.IsArchived) throw new BusinessRuleException("An archived task cannot be changed.");
        await _updateValidator.EnsureValidAsync(dto);
        if (task.Status == WorkStatus.Done)
            throw new BusinessRuleException("A completed task cannot be edited.");
        if (task.Status == WorkStatus.Review &&
            (dto.Title.Trim() != task.Title || TextHelper.CleanOrNull(dto.Description) != task.Description ||
             dto.EstimatedMinutes != task.EstimatedMinutes || dto.Priority != task.Priority || dto.Swimlane != task.Swimlane || (dto.ColumnId != null && dto.ColumnId.Value != task.ColumnId)))
            throw new BusinessRuleException("Task details are locked while the Team Leader is reviewing them. Add a comment if you need to provide more context.");
        string? pendingReviewLeadId = null;

        if (dto.TeamId != null && dto.TeamId.Value != task.TeamId)
        {
            if (task.Status == WorkStatus.Done || (task.Status == WorkStatus.Review && task.TeamId != null))
                throw new BusinessRuleException("The responsible team cannot be changed while the task is under review or completed.");
            var team = await _uow.Teams.GetWithMembersAsync(dto.TeamId.Value);
            if (team == null || team.WorkspaceId != workspaceId)
                throw new BusinessRuleException("Choose a team belonging to this workspace.");
            var lead = team.Members.FirstOrDefault(m => m.IsLead);
            var leadUser = lead == null ? null : await _users.FindByIdAsync(lead.UserId);
            var workspace = await _uow.Workspaces.GetWithMembersAsync(workspaceId);
            var leadWorkspaceMember = lead == null ? null : workspace?.Members.FirstOrDefault(m => m.UserId == lead.UserId);
            if (lead == null || leadUser?.JobRole != JobRole.TeamLeader || leadWorkspaceMember == null || leadWorkspaceMember.Role < WorkspaceRole.Member)
                throw new BusinessRuleException("The selected team must have a designated, active Team Leader.");
            if (task.AssigneeId != null && !team.Members.Any(m => m.UserId == task.AssigneeId && !m.IsLead))
                throw new BusinessRuleException("The current assignee must be a non-lead member of the selected team.");
            if (task.AssigneeId != null && lead.UserId == task.AssigneeId)
                throw new BusinessRuleException("The Team Leader cannot approve their own assigned task. Reassign it to another team member.");
            task.TeamId = team.Id;
            if (task.Status == WorkStatus.Review) pendingReviewLeadId = lead.UserId;
        }

        if (dto.ColumnId != null && dto.ColumnId.Value != task.ColumnId)
        {
            var project = await _uow.Projects.GetWithBoardsAsync(task.ProjectId) ?? throw new NotFoundException("Project not found.");
            var board = project.Boards.OrderBy(b => b.Position).FirstOrDefault() ?? throw new NotFoundException("The project has no board.");
            var targetColumn = board.Columns.FirstOrDefault(c => c.Id == dto.ColumnId.Value)
                ?? throw new BusinessRuleException("Choose a valid column of this project's board.");
            if (targetColumn.WipLimit is int limit)
            {
                var activeInColumn = (await _uow.Tasks.GetByProjectAsync(task.ProjectId))
                    .Count(x => x.ColumnId == targetColumn.Id && !x.IsArchived && x.Id != task.Id);
                if (activeInColumn >= limit)
                    throw new BusinessRuleException($"The '{targetColumn.Name}' column has reached its WIP limit ({limit}).");
            }
            task.ColumnId = dto.ColumnId.Value;
        }

        var oldPriority = task.Priority;
        var oldSwimlane = task.Swimlane;
        task.Title = dto.Title.Trim();
        task.Priority = dto.Priority;
        task.Swimlane = string.IsNullOrWhiteSpace(dto.Swimlane) ? null : dto.Swimlane.Trim();
        task.Description = TextHelper.CleanOrNull(dto.Description);
        task.EstimatedMinutes = dto.EstimatedMinutes;
        await _uow.SaveChangesAsync();

        if (pendingReviewLeadId != null && pendingReviewLeadId != userId)
            await _notifications.NotifyAsync(pendingReviewLeadId, $"\"{task.Title}\" is waiting for your review.", $"/tasks/{task.Id}");
        await _notifier.NotifyAsync(new TaskChangedEvent(workspaceId, task.ProjectId, task.Id, "TaskUpdated", userId, task.Title));
        await _audit.LogAsync(userId, "TaskUpdated", nameof(TaskItem), task.Id,
            $"{task.Title}; Priority: {oldPriority} -> {task.Priority}; Swimlane: {oldSwimlane ?? "(none)"} -> {task.Swimlane ?? "(none)"}", workspaceId);
        return TaskMapper.ToDto(task);
    }

    public async Task SetArchivedAsync(int taskId, string userId, bool archived)
    {
        var (task, workspaceId, member) = await _access.RequireAsync(taskId, userId, Permission.EditTasks);
        if (task.IsArchived == archived) return;
        if (archived && task.Status == WorkStatus.Review)
            throw new BusinessRuleException("A task waiting for Team Leader review cannot be archived.");
        if (member.Role < WorkspaceRole.Admin && task.CreatedById != userId && task.AssigneeId != userId)
            throw new UnauthorizedOperationException("Only the creator, the assignee, an Admin or the Owner can archive a task.");
        task.IsArchived = archived;
        await _uow.SaveChangesAsync();

        await _notifier.NotifyAsync(new TaskChangedEvent(workspaceId, task.ProjectId, task.Id, archived ? "TaskArchived" : "TaskRestored", userId, task.Title));
        await _audit.LogAsync(userId, archived ? "TaskArchived" : "TaskRestored", nameof(TaskItem), task.Id, task.Title, workspaceId);
    }

    private async Task EnsureCanBeAssignedAsync(int workspaceId, string assigneeId)
    {
        var workspace = (await _uow.Workspaces.GetWithMembersAsync(workspaceId))!;
        var assignee = workspace.Members.FirstOrDefault(m => m.UserId == assigneeId);
        if (assignee == null || assignee.Role < WorkspaceRole.Member)
            throw new BusinessRuleException("A task can only be assigned to a member who can work on it (Member, Admin or Owner).");
    }
}
