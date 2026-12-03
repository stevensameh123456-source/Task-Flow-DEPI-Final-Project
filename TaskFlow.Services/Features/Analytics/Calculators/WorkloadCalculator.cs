using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Analytics.DTOs;

namespace TaskFlow.Services.Features.Analytics.Calculators;

/// <summary>The work of each person: what is open, what is done, what is late, how much time was logged.</summary>
public static class WorkloadCalculator
{
    public static List<WorkloadDto> Calculate(IReadOnlyList<TaskItem> tasks, IReadOnlyList<TimeEntry> entries,
                                              IReadOnlyDictionary<string, string> names, DateTime today)
    {
        var userIds = tasks.Where(t => t.AssigneeId != null).Select(t => t.AssigneeId!)
                           .Concat(entries.Select(e => e.UserId)).Distinct();

        return userIds.Select(id =>
        {
            var mine = tasks.Where(t => t.AssigneeId == id).ToList();
            var open = mine.Where(t => t.Status != WorkStatus.Done).ToList();
            return new WorkloadDto
            {
                UserId = id,
                Name = names.TryGetValue(id, out var name) ? name : id,
                OpenTasks = open.Count,
                DoneTasks = mine.Count - open.Count,
                OverdueTasks = open.Count(t => t.DueDate != null && t.DueDate.Value.Date < today.Date),
                OpenEstimatedMinutes = open.Sum(t => t.EstimatedMinutes ?? 0),
                LoggedMinutes = entries.Where(e => e.UserId == id && e.EndedAt != null).Sum(e => e.Minutes)
            };
        })
        .OrderByDescending(w => w.OpenTasks).ThenByDescending(w => w.OpenEstimatedMinutes).ThenBy(w => w.Name)
        .ToList();
    }
}
