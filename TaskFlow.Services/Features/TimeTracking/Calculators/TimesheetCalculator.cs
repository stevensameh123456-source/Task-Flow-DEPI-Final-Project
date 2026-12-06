using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.TimeTracking.DTOs;

namespace TaskFlow.Services.Features.TimeTracking.Calculators;

public static class TimesheetCalculator
{
    /// <summary>One line per finished entry, newest first.</summary>
    public static List<TimesheetEntryDto> Build(IEnumerable<TimeEntry> entries, IReadOnlyDictionary<int, string> taskTitles,
                                                IReadOnlyDictionary<string, string> userNames, DateTime? from, DateTime? to) =>
        entries.Where(e => e.EndedAt != null
                           && (from == null || e.StartedAt.Date >= from.Value.Date)
                           && (to == null || e.StartedAt.Date <= to.Value.Date))
            .OrderByDescending(e => e.StartedAt).ThenByDescending(e => e.Id)
            .Select(e => new TimesheetEntryDto
            {
                Date = e.StartedAt.Date, UserId = e.UserId,
                UserName = userNames.TryGetValue(e.UserId, out var user) ? user : e.UserId,
                TaskId = e.TaskItemId,
                TaskTitle = taskTitles.TryGetValue(e.TaskItemId, out var title) ? title : "",
                Minutes = e.Minutes, Note = e.Note
            }).ToList();
}
