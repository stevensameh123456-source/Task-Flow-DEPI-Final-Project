namespace TaskFlow.Data.Entities;

public class TaskItem
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    /// <summary>The team responsible for delivery and review of this task.</summary>
    public int? TeamId { get; set; }
    public int ColumnId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public WorkStatus Status { get; set; } = WorkStatus.ToDo;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    /// <summary>Optional swimlane key used to group cards visually.</summary>
    public string? Swimlane { get; set; }
    public bool IsMilestone { get; set; }
    public string? AssigneeId { get; set; }
    public string CreatedById { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? CompletedAt { get; set; }
    /// <summary>The planned effort. Used by time tracking (week 3).</summary>
    public int? EstimatedMinutes { get; set; }
    /// <summary>When set, this task is a subtask of another task.</summary>
    public int? ParentTaskId { get; set; }
    public bool IsArchived { get; set; }

    // Single-stage sign-off: the responsible Team Leader approves Review directly into Done.
    public bool ReviewApproved { get; set; }
    public string? ReviewApprovedById { get; set; }
    public DateTime? ReviewApprovedAt { get; set; }
    public string? ApprovalFeedback { get; set; }
    /// <summary>Optimistic concurrency token; prevents two reviewers approving the same pending task.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
