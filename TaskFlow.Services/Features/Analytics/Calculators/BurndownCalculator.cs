using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Analytics.DTOs;

namespace TaskFlow.Services.Features.Analytics.Calculators;

/// <summary>Burndown numbers. Pure maths on a list of tasks: no database, easy to test.</summary>
public static class BurndownCalculator
{
    /// <summary>One point per day from <paramref name="from"/> to <paramref name="to"/> (both included).</summary>
    public static List<BurndownDataDto> Calculate(IReadOnlyList<TaskItem> tasks, DateTime from, DateTime to)
    {
        from = from.Date;
        to = to.Date;
        var points = new List<BurndownDataDto>();
        var totalDays = (to - from).TotalDays;

        int ScopeAt(DateTime day) => tasks.Count(t => t.CreatedAt.Date <= day);
        int DoneAt(DateTime day) => tasks.Count(t => t.CompletedAt != null && t.CompletedAt.Value.Date <= day);

        var startRemaining = ScopeAt(from) - DoneAt(from);
        for (var day = from; day <= to; day = day.AddDays(1))
        {
            // the ideal line goes in a straight line from "what was left on the first day" to 0 on the last day
            var ideal = totalDays == 0 ? 0 : startRemaining * (to - day).TotalDays / totalDays;
            points.Add(new BurndownDataDto { Date = day, Remaining = ScopeAt(day) - DoneAt(day), Ideal = Math.Round(ideal, 2) });
        }
        return points;
    }
}
