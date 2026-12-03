using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Automation.Interfaces;

namespace TaskFlow.Services.Features.Automation.Rules;

/// <summary>The LAST task of a project becomes Done: the project is archived by itself and the admins are told.</summary>
public class ProjectCompletedRule : IAutomationRule
{
    public string Name => "All tasks done -> project archived";

    public async Task<bool> AppliesAsync(AutomationContext ctx)
    {
        if (ctx.ChangedTask.Status != WorkStatus.Done) return false;
        var project = await ctx.Uow.Projects.GetWithBoardsAsync(ctx.ChangedTask.ProjectId);
        if (project == null || project.IsArchived) return false;

        var tasks = (await ctx.Uow.Tasks.GetByProjectAsync(project.Id)).Where(t => !t.IsArchived).ToList();
        return tasks.Count > 0 && tasks.All(t => t.Status == WorkStatus.Done);
    }

    public async Task<TaskItem?> ApplyAsync(AutomationContext ctx)
    {
        var project = (await ctx.Uow.Projects.GetWithBoardsAsync(ctx.ChangedTask.ProjectId))!;
        project.IsArchived = true; // "shifted" to the archive; an Admin can restore it
        await ctx.Uow.SaveChangesAsync();

        var workspace = await ctx.Uow.Workspaces.GetWithMembersAsync(ctx.WorkspaceId);
        if (workspace != null)
            foreach (var admin in workspace.Members.Where(m => m.Role >= WorkspaceRole.Admin && m.UserId != ctx.ActorUserId))
                await ctx.Notifications.NotifyAsync(admin.UserId, $"Project \"{project.Name}\" is complete and was archived.");
        return null;
    }
}
