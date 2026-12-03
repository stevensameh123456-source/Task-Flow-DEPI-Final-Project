using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.TimeTracking.Calculators;

/// <summary>How the company works: hours per day and which days are the weekend (Friday and Saturday in Egypt).</summary>
public class DeadlineOptions
{
    public double HoursPerDay { get; set; } = 8;
    public HashSet<DayOfWeek> WeekendDays { get; set; } = new() { DayOfWeek.Friday, DayOfWeek.Saturday };
}

/// <summary>Deadlines in working days (the weekend is skipped).</summary>
public class DeadlineCalculator
{
    private readonly DeadlineOptions _options;
    public DeadlineCalculator(DeadlineOptions options) => _options = options;

    /// <summary>Due date from a start date and the estimated hours. 16 hours at 8 hours a day = 2 working days.</summary>
    public DateTime CalculateDueDate(DateTime start, double estimatedHours)
    {
        var days = (int)Math.Ceiling(estimatedHours / _options.HoursPerDay);
        var first = NextWorkingDay(start.Date);   // work cannot start on the weekend
        return AddWorkingDays(first, Math.Max(days, 1) - 1); // the first day already counts
    }

    /// <summary>Number of working days from <paramref name="from"/> to <paramref name="to"/> (both included).</summary>
    public int CountWorkingDays(DateTime from, DateTime to)
    {
        var count = 0;
        for (var day = from.Date; day <= to.Date; day = day.AddDays(1))
            if (!IsWeekend(day)) count++;
        return count;
    }

    public bool IsOverdue(TaskItem task, DateTime now) =>
        task.DueDate != null && task.Status != WorkStatus.Done && task.DueDate.Value.Date < now.Date;

    /// <summary>Working days left until the due date (0 = due today, negative = late). Null when there is no due date.</summary>
    public int? WorkingDaysRemaining(TaskItem task, DateTime now)
    {
        if (task.DueDate == null) return null;
        var today = now.Date;
        var due = task.DueDate.Value.Date;
        if (due >= today) return CountWorkingDays(today, due) - 1; // today does not count as a day "left"
        return -(CountWorkingDays(due, today) - 1);                // late: negative
    }

    private bool IsWeekend(DateTime day) => _options.WeekendDays.Contains(day.DayOfWeek);

    private DateTime NextWorkingDay(DateTime day)
    {
        while (IsWeekend(day)) day = day.AddDays(1);
        return day;
    }

    private DateTime AddWorkingDays(DateTime day, int count)
    {
        while (count > 0)
        {
            day = NextWorkingDay(day.AddDays(1));
            count--;
        }
        return day;
    }
}
