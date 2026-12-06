using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.TimeTracking.DTOs;

namespace TaskFlow.Services.Features.TimeTracking.Mappers;

public static class TimeEntryMapper
{
    public static TimeEntryResponseDto ToDto(TimeEntry e) => new()
    {
        Id = e.Id, TaskItemId = e.TaskItemId, UserId = e.UserId, StartedAt = e.StartedAt, EndedAt = e.EndedAt,
        Minutes = e.Minutes, Note = e.Note, IsManual = e.IsManual
    };
}
