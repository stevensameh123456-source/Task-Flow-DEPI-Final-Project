using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Analytics.DTOs;

namespace TaskFlow.Services.Features.Analytics.Calculators;

public static class TaskCompletionCalculator
{
    public static StatusBreakdownDto Calculate(IReadOnlyList<TaskItem> tasks, DateTime today) => new()
    {
        Counts = Enum.GetValues<WorkStatus>().ToDictionary(s => s, s => tasks.Count(t => t.Status == s)),
        Total = tasks.Count,
        Done = tasks.Count(t => t.Status == WorkStatus.Done),
        CompletionPercent = ProgressCalculator.CompletionPercent(tasks),
        Overdue = tasks.Count(t => t.Status != WorkStatus.Done && t.DueDate != null && t.DueDate.Value.Date < today.Date),
        UnassignedOpen = tasks.Count(t => t.Status != WorkStatus.Done && t.AssigneeId == null)
    };
}
