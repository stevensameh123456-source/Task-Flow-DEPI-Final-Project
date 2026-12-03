using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Notifications.Interfaces;

namespace TaskFlow.Services.Features.Automation.Interfaces;

/// <summary>What a rule needs to do its job.</summary>
public record AutomationContext(TaskItem ChangedTask, string ActorUserId, int WorkspaceId, IUnitOfWork Uow,
    INotificationService Notifications, IUserDirectory Users);

/// <summary>
/// One automatic behaviour. To add a new rule: write a class that implements this interface and add ONE line in
/// ServiceCollectionExtensions. The engine itself never changes (open / closed principle).
/// </summary>
public interface IAutomationRule
{
    string Name { get; }

    /// <summary>Should this rule fire for the task that just changed?</summary>
    Task<bool> AppliesAsync(AutomationContext context);

    /// <summary>Does the work. Returns another task it changed (so the engine checks the rules for that task too), or null.</summary>
    Task<TaskItem?> ApplyAsync(AutomationContext context);
}
