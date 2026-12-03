
using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Automation.Interfaces;

namespace TaskFlow.Services.Features.Automation.Rules;

/// <summary>
/// When a task enters Review, notify only the designated lead of its responsible team.
/// </summary>
public class TaskEnteredReviewRule : IAutomationRule
{
    public string Name => "Task in Review -> notify responsible Team Leader";

    public Task<bool> AppliesAsync(AutomationContext ctx) =>
        Task.FromResult(
            ctx.ChangedTask.Status == WorkStatus.Review &&
            ctx.ChangedTask.TeamId.HasValue
        );

    public async Task<TaskItem?> ApplyAsync(AutomationContext ctx)
    {
        if (ctx.ChangedTask.TeamId is not int teamId)
            return null;

        var team = await ctx.Uow.Teams.GetWithMembersAsync(teamId);

        if (team == null || team.WorkspaceId != ctx.WorkspaceId)
            return null;

        var lead = team.Members.FirstOrDefault(m => m.IsLead);

        if (lead == null)
            return null;

        var leadUser = await ctx.Users.FindByIdAsync(lead.UserId);

        if (leadUser?.JobRole != JobRole.TeamLeader)
            return null;

        await ctx.Notifications.NotifyAsync(
            lead.UserId,
            $"\"{ctx.ChangedTask.Title}\" is waiting for your review.",
            $"/tasks/{ctx.ChangedTask.Id}"
        );

        return null;
    }
}
