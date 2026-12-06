using TaskFlow.Data.Entities;
namespace TaskFlow.Services.Features.Tasks.DTOs;

public class UpdateTaskDto
{
    public string Title { get; set; } = "";
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public string? Swimlane { get; set; }
    public string? Description { get; set; }
    public int? EstimatedMinutes { get; set; }
    /// <summary>Moves the task to another column of the same board. Null = leave it where it is.</summary>
    public int? ColumnId { get; set; }
    public int? TeamId { get; set; }
}
