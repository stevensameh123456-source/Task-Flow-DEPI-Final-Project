using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Analytics.Calculators;

public static class ProgressCalculator
{
    /// <summary>Share of done tasks, 0 to 100, one decimal. No tasks = 0.</summary>
    public static double CompletionPercent(IReadOnlyCollection<TaskItem> tasks) =>
        tasks.Count == 0 ? 0 : Math.Round(100.0 * tasks.Count(t => t.Status == WorkStatus.Done) / tasks.Count, 1);
}
