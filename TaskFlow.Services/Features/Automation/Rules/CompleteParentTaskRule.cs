using TaskFlow.Data.Entities;
using TaskFlow.Services.DesignPatterns.State;
using TaskFlow.Services.Features.Automation.Interfaces;

namespace TaskFlow.Services.Features.Automation.Rules;

/// <summary>When the LAST subtask becomes Done: move the parent task to Review for a human approval.</summary>
public class CompleteParentTaskRule : IAutomationRule
{
    public string Name => "All subtasks done -> parent task Review";

    public async Task<bool> AppliesAsync(AutomationContext ctx)
    {
        if (ctx.ChangedTask.ParentTaskId is not int parentId || ctx.ChangedTask.Status != WorkStatus.Done) return false;

        var parent = await ctx.Uow.Tasks.GetByIdAsync(parentId);
        if (parent == null || parent.IsArchived || parent.Status == WorkStatus.Done) return false;

        var subtasks = (await ctx.Uow.Tasks.GetSubtasksAsync(parentId)).Where(s => !s.IsArchived).ToList();
        return subtasks.Count > 0 && subtasks.All(s => s.Status == WorkStatus.Done);
    }

    public async Task<TaskItem?> ApplyAsync(AutomationContext ctx)
    {
        var parent = await ctx.Uow.Tasks.GetByIdAsync(ctx.ChangedTask.ParentTaskId!.Value);
        if (parent == null) return null;

        // Completing every subtask is not a substitute for the human approval gate.
        // Move the parent to Review and let a Team Leader approve it before it can reach Done.
        if (parent.Status != WorkStatus.Review)
            TaskStateContext.AdvanceTo(parent, WorkStatus.Review);

        await ctx.Uow.SaveChangesAsync();

        if (parent.AssigneeId != null && parent.AssigneeId != ctx.ActorUserId)
            await ctx.Notifications.NotifyAsync(parent.AssigneeId,
                $"All subtasks of \"{parent.Title}\" are complete. The parent task is waiting for Team Leader review.", $"/tasks/{parent.Id}");
        return parent; // the Review notification rule will notify the Team Leaders
    }
}
