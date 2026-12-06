using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.TimeTracking.DTOs;

namespace TaskFlow.Services.Features.TimeTracking.Interfaces;

public interface ITimeTrackingService
{
    /// <summary>Starts a timer on the task. A person has ONE running timer: if another one runs, it is stopped first.</summary>
    Task<TimerStartResultDto> StartTimerAsync(string userId, StartTimeEntryDto dto);
    /// <summary>Stops the running timer. Returns the finished entry, or null when no timer was running.</summary>
    Task<TimeEntryResponseDto?> StopTimerAsync(string userId);
    Task<TimeEntryResponseDto?> GetRunningAsync(string userId);
    /// <summary>Time typed by hand: 1 minute to 24 hours, not in the future, not older than 30 days, max 24 hours a day.</summary>
    Task<TimeEntryResponseDto> AddManualEntryAsync(string userId, AddManualTimeEntryDto dto);
    /// <summary>The owner of the entry, or an Admin / Owner, can delete it.</summary>
    Task DeleteEntryAsync(int entryId, string userId);
    /// <summary>The time entries of a task (oldest first), so the page can show and delete them.</summary>
    Task<List<TimeEntryResponseDto>> GetEntriesAsync(int taskId, string userId);
    Task<EstimateVsActualDto> GetTaskSummaryAsync(int taskId, string userId);
    /// <summary>The timesheet of a project (who logged what, when).</summary>
    Task<List<TimesheetEntryDto>> GetTimesheetAsync(int projectId, string userId, DateTime? from = null, DateTime? to = null);
}
