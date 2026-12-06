using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Analytics.DTOs;

namespace TaskFlow.Services.Features.Analytics.Calculators;

public static class PerformanceCalculator
{
    public static EmployeePerformanceDto Calculate(string userId, string name, IReadOnlyList<TaskItem> allTasks, IReadOnlyList<TimeEntry> entries, DateTime today)
    {
        var mine = allTasks.Where(t => t.AssigneeId == userId && !t.IsArchived).ToList();
        var done = mine.Where(t => t.Status == WorkStatus.Done).ToList();
        var completedWithDeadline = done.Where(t => t.CompletedAt != null && t.DueDate != null).ToList();
        var onTime = completedWithDeadline.Count == 0
            ? 0
            : (int)Math.Round(100.0 * completedWithDeadline.Count(t => t.CompletedAt!.Value.Date <= t.DueDate!.Value.Date) / completedWithDeadline.Count);
        var overdue = mine.Count(t => t.Status != WorkStatus.Done && t.DueDate != null && t.DueDate.Value.Date < today.Date);
        var completion = mine.Count == 0 ? 0 : (int)Math.Round(100.0 * done.Count / mine.Count);

        // Do not reward raw hours: tracked time is displayed for context, not treated as productivity.
        // Volume is deliberately capped so a few very small tasks cannot dominate the ranking.
        var punctualityComponent = completedWithDeadline.Count == 0 ? 15.0 : onTime * 0.30;
        var score = (completion * 0.45) + punctualityComponent + (Math.Min(done.Count, 10) * 2.0) - Math.Min(overdue * 2.0, 15.0);
        var boundedScore = Math.Clamp((int)Math.Round(score), 0, 100);

        return new EmployeePerformanceDto
        {
            UserId = userId, Name = name, Assigned = mine.Count,
            Open = mine.Count - done.Count, Done = done.Count, Overdue = overdue,
            LoggedMinutes = entries.Where(e => e.UserId == userId && e.EndedAt != null).Sum(e => e.Minutes),
            OnTimePercent = onTime, CompletionPercent = completion, PerformanceScore = boundedScore
        };
    }
}
