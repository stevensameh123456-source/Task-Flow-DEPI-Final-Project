using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.DesignPatterns.State;
using TaskFlow.Services.Features.Notifications.Interfaces;
using TaskFlow.Services.Features.Permissions.Policies;
using TaskFlow.Services.Features.TaskWorkflow.Interfaces;
using TaskFlow.Services.Features.Tasks.Services;

namespace TaskFlow.Services.Features.TaskWorkflow.Services;

/// <summary>Owns the only application path that can approve a task into Done.</summary>
public sealed class TaskApprovalService : ITaskApprovalService
{
    private readonly IUnitOfWork _uow;
    private readonly IUserDirectory _users;
    private readonly TaskAccess _access;
    private readonly INotificationService _notifications;
    private readonly ITaskChangeNotifier _taskNotifier;
    private readonly IAuditLogger _audit;
    private readonly IClock _clock;

    public TaskApprovalService(IUnitOfWork uow, IUserDirectory users, TaskAccess access,
        INotificationService notifications, ITaskChangeNotifier taskNotifier, IAuditLogger audit, IClock clock)
    {
        _uow = uow;
        _users = users;
        _access = access;
        _notifications = notifications;
        _taskNotifier = taskNotifier;
        _audit = audit;
        _clock = clock;
    }

    public async Task<bool> CanReviewAsync(int taskId, string userId)
    {
        var (task, workspaceId, member) = await _access.RequireAsync(taskId, userId, Permission.ViewProjects);
        if (member.Role < WorkspaceRole.Member || task.IsArchived || task.TeamId is not int teamId || task.Status != WorkStatus.Review) return false;
        var team = await _uow.Teams.GetWithMembersAsync(teamId);
        if (team == null || team.WorkspaceId != workspaceId) return false;
        var lead = team.Members.FirstOrDefault(m => m.IsLead);
        if (lead?.UserId != userId || task.AssigneeId == userId) return false;
        var leadUser = await _users.FindByIdAsync(userId);
        return leadUser?.JobRole == JobRole.TeamLeader;
    }

    public async Task DecideAsync(int taskId, string userId, bool accept, string? feedback)
    {
        var (task, workspaceId, member) = await _access.RequireAsync(taskId, userId, Permission.ViewProjects);
        if (member.Role < WorkspaceRole.Member)
            throw new UnauthorizedOperationException("Only an active workspace member can review tasks.");
        if (task.IsArchived) throw new BusinessRuleException("An archived task cannot be reviewed.");
        if (task.Status != WorkStatus.Review)
            throw new BusinessRuleException("This task is not waiting for review.");
        if (!await CanReviewAsync(taskId, userId))
            throw new UnauthorizedOperationException("Only the Team Leader assigned to this task's team can approve or reject it.");

        task.ApprovalFeedback = string.IsNullOrWhiteSpace(feedback) ? null : feedback.Trim();
        if (task.ApprovalFeedback?.Length > 1000)
            throw new BusinessRuleException("Review feedback cannot exceed 1000 characters.");

        if (accept)
        {
            TaskStateContext.Transition(task, WorkStatus.Done);
            task.ReviewApproved = true;
            task.ReviewApprovedById = userId;
            task.ReviewApprovedAt = _clock.UtcNow;
        }
        else
        {
            TaskStateContext.Transition(task, WorkStatus.InProgress);
            task.ReviewApproved = false;
            task.ReviewApprovedById = null;
            task.ReviewApprovedAt = null;
        }

        // The status and approval record are persisted together before any notifications are dispatched.
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, accept ? "TaskApproved" : "TaskChangesRequested", nameof(TaskItem), task.Id,
            task.ApprovalFeedback ?? task.Title, workspaceId);

        var recipients = new HashSet<string>();
        if (!string.IsNullOrWhiteSpace(task.AssigneeId) && task.AssigneeId != userId) recipients.Add(task.AssigneeId);
        if (!string.IsNullOrWhiteSpace(task.CreatedById) && task.CreatedById != userId) recipients.Add(task.CreatedById);
        var message = accept
            ? $"Your task \"{task.Title}\" was approved by its Team Leader and moved to Done."
            : $"Changes were requested for \"{task.Title}\". {task.ApprovalFeedback}";
        foreach (var recipient in recipients)
            await _notifications.NotifyAsync(recipient, message, $"/tasks/{task.Id}");

        await _taskNotifier.NotifyAsync(new TaskChangedEvent(workspaceId, task.ProjectId, task.Id,
            accept ? "TaskApproved" : "TaskChangesRequested", userId, task.Status.ToString()));
    }
}
