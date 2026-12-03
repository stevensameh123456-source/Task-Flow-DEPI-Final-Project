using FluentValidation;
using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Permissions.Interfaces;
using TaskFlow.Services.Features.Permissions.Policies;
using TaskFlow.Services.Features.Tasks.Services;
using TaskFlow.Services.Features.TimeTracking.Calculators;
using TaskFlow.Services.Features.TimeTracking.DTOs;
using TaskFlow.Services.Features.TimeTracking.Interfaces;
using TaskFlow.Services.Features.TimeTracking.Mappers;
using TaskFlow.Services.Features.TimeTracking.Policies;

namespace TaskFlow.Services.Features.TimeTracking.Services;

public class TimeTrackingService : ITimeTrackingService
{
    public const int MaxTimerMinutes = TimeTrackingLimits.MaxTimerMinutes;
    public const int MaxDayMinutes = TimeTrackingLimits.MaxDayMinutes;
    public const int MaxDaysBack = TimeTrackingLimits.MaxDaysBack;

    private readonly IUnitOfWork _uow;
    private readonly TaskAccess _access;
    private readonly IPermissionService _permissions;
    private readonly IUserDirectory _users;
    private readonly IClock _clock;
    private readonly IAuditLogger _audit;
    private readonly IValidator<StartTimeEntryDto> _startValidator;
    private readonly IValidator<AddManualTimeEntryDto> _manualValidator;

    public TimeTrackingService(IUnitOfWork uow, TaskAccess access, IPermissionService permissions, IUserDirectory users, IClock clock, IAuditLogger audit,
                               IValidator<StartTimeEntryDto> startValidator, IValidator<AddManualTimeEntryDto> manualValidator)
    {
        _uow = uow;
        _access = access;
        _permissions = permissions;
        _users = users;
        _clock = clock;
        _audit = audit;
        _startValidator = startValidator;
        _manualValidator = manualValidator;
    }

    // ------------------------------------------------------------------ timer
    public async Task<TimerStartResultDto> StartTimerAsync(string userId, StartTimeEntryDto dto)
    {
        await _startValidator.EnsureValidAsync(dto);
        var (task, workspaceId, _) = await _access.RequireAsync(dto.TaskId, userId, Permission.EditTasks);
        if (task.IsArchived) throw new BusinessRuleException("You cannot track time on an archived task.");
        if (task.Status == WorkStatus.Done) throw new BusinessRuleException("You cannot start a timer on a Done task. Re-open it first.");

        TimeEntry? stopped = null;
        var running = await _uow.TimeEntries.GetRunningAsync(userId);
        if (running != null)
        {
            if (running.TaskItemId == dto.TaskId) throw new BusinessRuleException("The timer is already running on this task.");
            TimeCalculator.Finish(running, _clock.UtcNow); // one timer at a time: the old one stops now
            stopped = running;
        }

        var entry = new TimeEntry { TaskItemId = dto.TaskId, UserId = userId, StartedAt = _clock.UtcNow };
        await _uow.TimeEntries.AddAsync(entry);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "TimerStarted", nameof(TimeEntry), entry.Id, $"Task #{task.Id}", workspaceId);
        if (stopped != null)
        {
            var stoppedWorkspaceId = await _uow.Tasks.GetWorkspaceIdAsync(stopped.TaskItemId);
            await _audit.LogAsync(userId, "TimerStopped", nameof(TimeEntry), stopped.Id, $"Task #{stopped.TaskItemId}; switched to task #{task.Id}", stoppedWorkspaceId);
        }
        return new TimerStartResultDto { Started = TimeEntryMapper.ToDto(entry), Stopped = stopped == null ? null : TimeEntryMapper.ToDto(stopped) };
    }

    public async Task<TimeEntryResponseDto?> StopTimerAsync(string userId)
    {
        var running = await _uow.TimeEntries.GetRunningAsync(userId);
        if (running == null) return null;

        TimeCalculator.Finish(running, _clock.UtcNow);
        await _uow.SaveChangesAsync();
        var workspaceId = await _uow.Tasks.GetWorkspaceIdAsync(running.TaskItemId);
        await _audit.LogAsync(userId, "TimerStopped", nameof(TimeEntry), running.Id, $"Task #{running.TaskItemId}; {running.Minutes} minutes", workspaceId);
        return TimeEntryMapper.ToDto(running);
    }

    public async Task<TimeEntryResponseDto?> GetRunningAsync(string userId)
    {
        var running = await _uow.TimeEntries.GetRunningAsync(userId);
        return running == null ? null : TimeEntryMapper.ToDto(running);
    }

    // ------------------------------------------------------------------ manual entries
    public async Task<TimeEntryResponseDto> AddManualEntryAsync(string userId, AddManualTimeEntryDto dto)
    {
        var (task, workspaceId, _) = await _access.RequireAsync(dto.TaskId, userId, Permission.EditTasks);
        if (task.IsArchived) throw new BusinessRuleException("You cannot log time on an archived task.");
        await _manualValidator.EnsureValidAsync(dto);

        var today = _clock.UtcNow.Date;
        if (dto.Date.Date > today) throw new BusinessRuleException("You cannot log time in the future.");
        if (dto.Date.Date < today.AddDays(-MaxDaysBack)) throw new BusinessRuleException($"You cannot log time older than {MaxDaysBack} days.");

        var alreadyThatDay = await _uow.TimeEntries.SumMinutesOnDateAsync(userId, dto.Date);
        if (alreadyThatDay + dto.Minutes > MaxDayMinutes)
            throw new BusinessRuleException($"You already logged {alreadyThatDay} minutes on {dto.Date:yyyy-MM-dd}. A day has only 24 hours.");

        var entry = new TimeEntry
        {
            TaskItemId = dto.TaskId, UserId = userId, IsManual = true, Note = TextHelper.CleanOrNull(dto.Note), Minutes = dto.Minutes,
            StartedAt = dto.Date.Date, EndedAt = dto.Date.Date.AddMinutes(dto.Minutes)
        };
        await _uow.TimeEntries.AddAsync(entry);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "ManualTimeLogged", nameof(TimeEntry), entry.Id, $"Task #{task.Id}; {entry.Minutes} minutes", workspaceId);
        return TimeEntryMapper.ToDto(entry);
    }

    public async Task DeleteEntryAsync(int entryId, string userId)
    {
        var entry = await _uow.TimeEntries.GetByIdAsync(entryId) ?? throw new NotFoundException("Time entry not found.");
        var (_, workspaceId, member) = await _access.RequireAsync(entry.TaskItemId, userId, Permission.EditTasks);
        if (entry.UserId != userId && member.Role < WorkspaceRole.Admin)
            throw new UnauthorizedOperationException("Only the owner of the entry, an Admin or the Owner can delete it.");

        _uow.TimeEntries.Remove(entry);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "TimeEntryDeleted", nameof(TimeEntry), entry.Id, $"Task #{entry.TaskItemId}; {entry.Minutes} minutes", workspaceId);
    }

    // ------------------------------------------------------------------ estimated versus actual + timesheet
    public async Task<List<TimeEntryResponseDto>> GetEntriesAsync(int taskId, string userId)
    {
        await _access.RequireAsync(taskId, userId, Permission.ViewProjects);
        var entries = await _uow.TimeEntries.GetByTaskAsync(taskId);
        return entries.Select(TimeEntryMapper.ToDto).ToList();
    }

    public async Task<EstimateVsActualDto> GetTaskSummaryAsync(int taskId, string userId)
    {
        var (task, _, _) = await _access.RequireAsync(taskId, userId, Permission.ViewProjects);
        var entries = await _uow.TimeEntries.GetByTaskAsync(taskId);
        return TimeCalculator.Summarize(taskId, task.EstimatedMinutes, entries, _clock.UtcNow);
    }

    public async Task<List<TimesheetEntryDto>> GetTimesheetAsync(int projectId, string userId, DateTime? from = null, DateTime? to = null)
    {
        var project = await _uow.Projects.GetWithBoardsAsync(projectId) ?? throw new NotFoundException("Project not found.");
        await _permissions.RequireAsync(project.WorkspaceId, userId, Permission.ViewProjects);

        var entries = await _uow.TimeEntries.GetByProjectAsync(projectId);
        var titles = (await _uow.Tasks.GetByProjectAsync(projectId)).ToDictionary(t => t.Id, t => t.Title);
        var names = await _users.NamesAsync(entries.Select(e => e.UserId));
        return TimesheetCalculator.Build(entries, titles, names, from, to);
    }
}
