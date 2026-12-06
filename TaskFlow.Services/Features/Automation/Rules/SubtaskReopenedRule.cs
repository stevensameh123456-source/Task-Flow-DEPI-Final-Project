using TaskFlow.Data.Entities;
using TaskFlow.Services.DesignPatterns.State;
using TaskFlow.Services.Features.Automation.Interfaces;

namespace TaskFlow.Services.Features.Automation.Rules;

/// <summary>
/// The opposite rule: a subtask is no longer Done but its parent is Done, so the parent goes back to In Progress.
/// It keeps the data consistent, also after an Undo.
/// </summary>
public class SubtaskReopenedRule : IAutomationRule
{
    public string Name => "Subtask re-opened -> parent task back to In Progress";

    public async Task<bool> AppliesAsync(AutomationContext ctx)
    {
        if (ctx.ChangedTask.ParentTaskId is not int parentId || ctx.ChangedTask.Status == WorkStatus.Done) return false;
        var parent = await ctx.Uow.Tasks.GetByIdAsync(parentId);
        return parent != null && !parent.IsArchived && parent.Status == WorkStatus.Done;
    }

    public async Task<TaskItem?> ApplyAsync(AutomationContext ctx)
    {
        var parent = await ctx.Uow.Tasks.GetByIdAsync(ctx.ChangedTask.ParentTaskId!.Value);
        if (parent == null) return null;

        TaskStateContext.Transition(parent, WorkStatus.InProgress);
        await ctx.Uow.SaveChangesAsync();

        if (parent.AssigneeId != null && parent.AssigneeId != ctx.ActorUserId)
            await ctx.Notifications.NotifyAsync(parent.AssigneeId,
                $"The subtask \"{ctx.ChangedTask.Title}\" was re-opened: \"{parent.Title}\" is back In Progress.", $"/tasks/{parent.Id}");
        return parent;
    }
}
