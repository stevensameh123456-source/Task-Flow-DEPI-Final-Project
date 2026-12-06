using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Analytics.DTOs;

namespace TaskFlow.Services.Features.Analytics.Calculators;

public static class BurnupCalculator
{
    /// <summary>One point per day: the whole scope of the project (it grows when tasks are added) and what is completed.</summary>
    public static List<BurnupDataDto> Calculate(IReadOnlyList<TaskItem> tasks, DateTime from, DateTime to)
    {
        var points = new List<BurnupDataDto>();
        for (var day = from.Date; day <= to.Date; day = day.AddDays(1))
            points.Add(new BurnupDataDto
            {
                Date = day,
                Scope = tasks.Count(t => t.CreatedAt.Date <= day),
                Completed = tasks.Count(t => t.CompletedAt != null && t.CompletedAt.Value.Date <= day)
            });
        return points;
    }
}
