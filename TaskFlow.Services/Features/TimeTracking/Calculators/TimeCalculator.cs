using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.TimeTracking.DTOs;
using TaskFlow.Services.Features.TimeTracking.Policies;

namespace TaskFlow.Services.Features.TimeTracking.Calculators;

/// <summary>Pure maths of the time tracking: no database, easy to test.</summary>
public static class TimeCalculator
{
    /// <summary>Closes a running entry: whole minutes, at least 1, at most 12 hours.</summary>
    public static void Finish(TimeEntry entry, DateTime now)
    {
        var minutes = (int)Math.Round((now - entry.StartedAt).TotalMinutes);
        if (minutes > TimeTrackingLimits.MaxTimerMinutes)
        {
            minutes = TimeTrackingLimits.MaxTimerMinutes;
            entry.Note = "Timer capped at 12 hours (was it forgotten?)";
            entry.EndedAt = entry.StartedAt.AddMinutes(TimeTrackingLimits.MaxTimerMinutes);
        }
        else
        {
            entry.EndedAt = now;
        }
        entry.Minutes = Math.Max(1, minutes);
    }

    /// <summary>The minutes of an entry; a timer that is still running counts with the time it has run so far.</summary>
    public static int MinutesOf(TimeEntry entry, DateTime now) =>
        entry.EndedAt != null ? entry.Minutes : Math.Min(TimeTrackingLimits.MaxTimerMinutes, (int)Math.Round((now - entry.StartedAt).TotalMinutes));

    public static EstimateVsActualDto Summarize(int taskId, int? estimatedMinutes, IReadOnlyList<TimeEntry> entries, DateTime now)
    {
        var summary = new EstimateVsActualDto
        {
            TaskId = taskId,
            EstimatedMinutes = estimatedMinutes,
            ActualMinutes = entries.Sum(e => MinutesOf(e, now)),
            PerUser = entries.GroupBy(e => e.UserId).Select(g => new UserTimeDto { UserId = g.Key, Minutes = g.Sum(e => MinutesOf(e, now)) })
                             .OrderByDescending(u => u.Minutes).ThenBy(u => u.UserId).ToList()
        };

        if (estimatedMinutes is not > 0)
        {
            summary.Status = TimeStatus.NoEstimate;
            return summary;
        }

        summary.DifferenceMinutes = summary.ActualMinutes - estimatedMinutes.Value;
        summary.PercentUsed = Math.Round(100.0 * summary.ActualMinutes / estimatedMinutes.Value, 1);
        summary.Status = summary.PercentUsed > 100 ? TimeStatus.Over
                       : summary.PercentUsed >= TimeTrackingLimits.WarningPercent ? TimeStatus.Warning
                       : TimeStatus.OnTrack;
        return summary;
    }
}
