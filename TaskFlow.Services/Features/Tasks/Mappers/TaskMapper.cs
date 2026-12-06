using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Tasks.DTOs;

namespace TaskFlow.Services.Features.Tasks.Mappers;

public static class TaskMapper
{
    public static TaskResponseDto ToDto(TaskItem task) => new()
    {
        Id = task.Id, ProjectId = task.ProjectId, TeamId = task.TeamId, ColumnId = task.ColumnId, Title = task.Title, Description = task.Description,
        Status = task.Status, Priority = task.Priority, Swimlane = task.Swimlane, AssigneeId = task.AssigneeId, CreatedById = task.CreatedById, CreatedAt = task.CreatedAt,
        StartDate = task.StartDate, DueDate = task.DueDate, CompletedAt = task.CompletedAt, EstimatedMinutes = task.EstimatedMinutes,
        ParentTaskId = task.ParentTaskId, IsArchived = task.IsArchived, IsMilestone = task.IsMilestone,
        ReviewApproved = task.ReviewApproved,
        ApprovalFeedback = task.ApprovalFeedback
    };
}
