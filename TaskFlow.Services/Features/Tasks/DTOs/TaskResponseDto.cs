using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Tasks.DTOs;

public class TaskResponseDto
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public int? TeamId { get; set; }
    public int ColumnId { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public WorkStatus Status { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public string? Swimlane { get; set; }
    public string? AssigneeId { get; set; }
    public string CreatedById { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int? EstimatedMinutes { get; set; }
    public int? ParentTaskId { get; set; }
    public bool IsArchived { get; set; }
    public bool IsMilestone { get; set; }
    public bool ReviewApproved { get; set; }
    public string? ApprovalFeedback { get; set; }
}
