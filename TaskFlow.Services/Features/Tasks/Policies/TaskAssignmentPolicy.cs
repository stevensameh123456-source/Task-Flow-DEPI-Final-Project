using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Exceptions;

namespace TaskFlow.Services.Features.Tasks.Policies;

/// <summary>Who may receive a task: a member of the workspace who can work (Member, Admin or Owner). A Viewer cannot.</summary>
public static class TaskAssignmentPolicy
{
    public static void Ensure(Workspace workspace, string assigneeId, TaskItem task)
    {
        var assignee = workspace.Members.FirstOrDefault(m => m.UserId == assigneeId);
        if (assignee == null || assignee.Role < WorkspaceRole.Member)
            throw new BusinessRuleException("A task can only be assigned to a member who can work on it (Member, Admin or Owner).");
        if (task.AssigneeId == assigneeId)
            throw new BusinessRuleException("The task is already assigned to this person.");
    }
}
