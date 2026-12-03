using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Automation.Interfaces;

public interface IAutomationService
{
    /// <summary>Runs every automation rule for a task that just changed. Returns the names of the rules that fired.</summary>
    Task<IReadOnlyList<string>> RunAsync(TaskItem changedTask, string actorUserId);
}
