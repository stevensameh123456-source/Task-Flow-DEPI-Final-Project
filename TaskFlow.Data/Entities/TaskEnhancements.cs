namespace TaskFlow.Data.Entities;

/// <summary>Extended task metadata. Existing Status workflow is intentionally unchanged.</summary>
public enum TaskPriority { Low = 0, Medium = 1, High = 2, Critical = 3 }
public enum TaskDependencyType { FinishToStart = 0, StartToStart = 1, FinishToFinish = 2, StartToFinish = 3 }

public class TaskLabel
{
    public int Id { get; set; }
    public int WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#6366f1";
    public string CreatedById { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class TaskLabelLink
{
    public int TaskItemId { get; set; }
    public int TaskLabelId { get; set; }
}

/// <summary>Additional assignees; TaskItem.AssigneeId remains the legacy/primary assignee for compatibility.</summary>
public class TaskAssignee
{
    public int TaskItemId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
}

public class TaskChecklistItem
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public int Position { get; set; }
    public string CreatedById { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
}

public class TaskCustomField
{
    public int Id { get; set; }
    public int WorkspaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FieldType { get; set; } = "Text";
    public bool IsRequired { get; set; }
    public int Position { get; set; }
}

public class TaskCustomFieldValue
{
    public int TaskItemId { get; set; }
    public int TaskCustomFieldId { get; set; }
    public string? Value { get; set; }
}

public class TaskDependency
{
    public int Id { get; set; }
    public int PredecessorTaskId { get; set; }
    public int SuccessorTaskId { get; set; }
    public TaskDependencyType Type { get; set; } = TaskDependencyType.FinishToStart;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class TaskPresence
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public DateTime LastSeenAtUtc { get; set; } = DateTime.UtcNow;
}

public class ProjectMilestone
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public string? Description { get; set; }
}
