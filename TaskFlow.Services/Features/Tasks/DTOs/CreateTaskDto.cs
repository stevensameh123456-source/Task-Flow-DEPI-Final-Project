using TaskFlow.Data.Entities;
namespace TaskFlow.Services.Features.Tasks.DTOs;

public class CreateTaskDto
{
    public string Title { get; set; } = "";
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public string? Swimlane { get; set; }
    public string? Description { get; set; }
    /// <summary>The column of the board. When null the first column is used.</summary>
    public int? ColumnId { get; set; }
    /// <summary>Team whose Team Leader is responsible for reviewing completion.</summary>
    public int? TeamId { get; set; }
    public string? AssigneeId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public int? EstimatedMinutes { get; set; }
    /// <summary>When set, the new task is a subtask of this task.</summary>
    public int? ParentTaskId { get; set; }
}
