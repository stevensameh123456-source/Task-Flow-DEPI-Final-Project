using FluentValidation;
using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.DesignPatterns.Command.Commands;
using TaskFlow.Services.DesignPatterns.Command.Interfaces;
using TaskFlow.Services.DesignPatterns.State;
using TaskFlow.Services.Features.Automation.Interfaces;
using TaskFlow.Services.Features.Notifications.Interfaces;
using TaskFlow.Services.Features.Permissions.Policies;
using TaskFlow.Services.Features.TaskWorkflow.DTOs;
using TaskFlow.Services.Features.TaskWorkflow.Interfaces;
using TaskFlow.Services.Features.Tasks.DTOs;
using TaskFlow.Services.Features.Tasks.Mappers;
using TaskFlow.Services.Features.Tasks.Policies;
using TaskFlow.Services.Features.Tasks.Services;

namespace TaskFlow.Services.Features.TaskWorkflow.Services;

public class TaskWorkflowService : ITaskWorkflowService
{
    private readonly IUnitOfWork _uow;
    private readonly IUserDirectory _users;
    private readonly TaskAccess _access;
    private readonly IUndoRedoManager _history;
    private readonly IAutomationService _automation;
    private readonly INotificationService _notifications;
    private readonly ITaskChangeNotifier _notifier;
    private readonly IAuditLogger _audit;
    private readonly IValidator<ChangeStatusDto> _statusValidator;
    private readonly IValidator<AssignTaskDto> _assignValidator;

    public TaskWorkflowService(IUnitOfWork uow, IUserDirectory users, TaskAccess access, IUndoRedoManager history, IAutomationService automation,
                               INotificationService notifications, ITaskChangeNotifier notifier, IAuditLogger audit,
                               IValidator<ChangeStatusDto> statusValidator, IValidator<AssignTaskDto> assignValidator)
    {
        _uow = uow;
        _users = users;
        _access = access;
        _history = history;
        _automation = automation;
        _notifications = notifications;
        _notifier = notifier;
        _audit = audit;
        _statusValidator = statusValidator;
        _assignValidator = assignValidator;
    }

    public async Task<WorkflowResultDto> ChangeStatusAsync(int taskId, string userId, ChangeStatusDto dto)
    {
        var (task, workspaceId, _) = await _access.RequireAsync(taskId, userId, Permission.EditTasks);
        EnsureActive(task);
        await _statusValidator.EnsureValidAsync(dto);

        if (dto.NewStatus == WorkStatus.Done)
            throw new BusinessRuleException("Only the responsible Team Leader can approve a task and move it to Done.");
        if (task.Status == WorkStatus.Review)
            throw new BusinessRuleException("A task waiting for review can only be moved by its responsible Team Leader's decision.");
        if (task.Status == WorkStatus.Done)
            throw new BusinessRuleException("An approved task is complete. Contact the responsible Team Leader if it must be reopened.");

        if (dto.NewStatus == WorkStatus.Review)
        {
            if (task.AssigneeId != userId)
                throw new BusinessRuleException("Only the assigned team member can submit this task for review.");
            if (task.TeamId is not int teamId)
                throw new BusinessRuleException("This task has no responsible team. Assign a team before requesting review.");
            var team = await _uow.Teams.GetWithMembersAsync(teamId);
            if (team == null || team.WorkspaceId != workspaceId)
                throw new BusinessRuleException("The responsible team is no longer available in this workspace.");
            var lead = team.Members.FirstOrDefault(m => m.IsLead);
            var leadUser = lead == null ? null : await _users.FindByIdAsync(lead.UserId);
            var workspace = await _uow.Workspaces.GetWithMembersAsync(workspaceId);
            var leadWorkspaceMember = lead == null ? null : workspace?.Members.FirstOrDefault(m => m.UserId == lead.UserId);
            if (lead == null || leadUser?.JobRole != JobRole.TeamLeader || leadWorkspaceMember == null || leadWorkspaceMember.Role < WorkspaceRole.Member)
                throw new BusinessRuleException("The responsible team must have an active workspace member with the Team Leader job role set as its lead.");
            if (lead.UserId == userId)
                throw new BusinessRuleException("The Team Leader cannot submit their own task for approval. Another team member must submit it.");
        }

        // 1) the change: State pattern inside a Command (so it can be undone)
        await _history.ExecuteAsync(userId, new MoveTaskCommand(taskId, dto.NewStatus));
        if (dto.NewStatus == WorkStatus.InProgress)
        {
            task.ReviewApproved = false;
            task.ReviewApprovedById = null;
            task.ReviewApprovedAt = null;
            task.ApprovalFeedback = null;
            await _uow.SaveChangesAsync();
        }
        await _audit.LogAsync(userId, "TaskStatusChanged", nameof(TaskItem), task.Id, dto.NewStatus.ToString(), workspaceId);
        await _notifier.NotifyAsync(new TaskChangedEvent(workspaceId, task.ProjectId, task.Id, "StatusChanged", userId, dto.NewStatus.ToString()));

        // 2) the automatic reactions
        var applied = await _automation.RunAsync(task, userId);
        return new WorkflowResultDto { Task = TaskMapper.ToDto(task), AppliedAutomations = applied };
    }

    public async Task<TaskResponseDto> AssignAsync(int taskId, string userId, AssignTaskDto dto)
    {
        var (task, workspaceId, _) = await _access.RequireAsync(taskId, userId, Permission.EditTasks);
        EnsureActive(task);
        if (task.Status == WorkStatus.Done || (task.Status == WorkStatus.Review && task.TeamId != null))
            throw new BusinessRuleException("A task cannot be reassigned while it is under review or completed.");
        await _assignValidator.EnsureValidAsync(dto);

        var workspace = (await _uow.Workspaces.GetWithMembersAsync(workspaceId))!;
        TaskAssignmentPolicy.Ensure(workspace, dto.AssigneeId, task);
        if (task.TeamId is int teamId)
        {
            var team = await _uow.Teams.GetWithMembersAsync(teamId);
            if (team == null || !team.Members.Any(m => m.UserId == dto.AssigneeId && !m.IsLead))
                throw new BusinessRuleException("The assignee must be a non-lead member of the task's responsible team.");
        }

        await _history.ExecuteAsync(userId, new AssignTaskCommand(taskId, dto.AssigneeId));
        await _audit.LogAsync(userId, "TaskAssigned", nameof(TaskItem), task.Id, dto.AssigneeId, workspaceId);
        await _notifier.NotifyAsync(new TaskChangedEvent(workspaceId, task.ProjectId, task.Id, "Assigned", userId, dto.AssigneeId));
        if (dto.AssigneeId != userId)
            await _notifications.NotifyAsync(dto.AssigneeId, $"You were assigned the task \"{task.Title}\".", $"/tasks/{task.Id}");
        return TaskMapper.ToDto(task);
    }

    public async Task<TaskResponseDto> ChangeDeadlineAsync(int taskId, string userId, UpdateDeadlineDto dto)
    {
        var (task, workspaceId, _) = await _access.RequireAsync(taskId, userId, Permission.EditTasks);
        EnsureActive(task);
        if (task.Status is WorkStatus.Review or WorkStatus.Done)
            throw new BusinessRuleException("A task deadline cannot be changed while it is under review or completed.");
        TaskDeadlinePolicy.Ensure(task, dto.DueDate);

        await _history.ExecuteAsync(userId, new UpdateTaskCommand(taskId, dto.DueDate));
        await _audit.LogAsync(userId, "TaskDeadlineChanged", nameof(TaskItem), task.Id, dto.DueDate?.ToString("O"), workspaceId);
        await _notifier.NotifyAsync(new TaskChangedEvent(workspaceId, task.ProjectId, task.Id, "DeadlineChanged", userId, dto.DueDate?.ToString("yyyy-MM-dd")));
        return TaskMapper.ToDto(task);
    }

    public async Task<IReadOnlyCollection<WorkStatus>> GetAllowedNextAsync(int taskId, string userId)
    {
        var (task, _, _) = await _access.RequireAsync(taskId, userId, Permission.ViewProjects);
        return task.Status is WorkStatus.Review or WorkStatus.Done
            ? Array.Empty<WorkStatus>()
            : TaskStateContext.AllowedNext(task);
    }

    // ------------------------------------------------------------------ undo / redo
    public async Task<UndoRedoResultDto?> UndoAsync(string userId) => await AfterHistoryAsync(userId, await _history.UndoAsync(userId), "Undo");
    public async Task<UndoRedoResultDto?> RedoAsync(string userId) => await AfterHistoryAsync(userId, await _history.RedoAsync(userId), "Redo");

    public bool CanUndo(string userId) => _history.CanUndo(userId);
    public bool CanRedo(string userId) => _history.CanRedo(userId);
    public string? NextUndoDescription(string userId) => _history.NextUndoDescription(userId);
    public string? NextRedoDescription(string userId) => _history.NextRedoDescription(userId);

    /// <summary>After an undo / redo: tell the screens, and when the status changed let the automation rules look at the task again (so a parent stays consistent).</summary>
    private async Task<UndoRedoResultDto?> AfterHistoryAsync(string userId, UndoRedoResultDto? result, string kind)
    {
        if (result == null) return null;

        var task = (await _uow.Tasks.GetByIdAsync(result.TaskId))!;
        var workspaceId = await _uow.Tasks.GetWorkspaceIdAsync(task.Id) ?? 0;
        await _notifier.NotifyAsync(new TaskChangedEvent(workspaceId, task.ProjectId, task.Id, kind, userId, result.Description));
        if (!result.StatusChanged) return result; // an assignee or a deadline did not change the status: nothing for the rules to do

        result.AppliedAutomations = await _automation.RunAsync(task, userId);
        return result;
    }

    private static void EnsureActive(TaskItem task)
    {
        if (task.IsArchived) throw new BusinessRuleException("An archived task cannot be changed.");
    }
}
