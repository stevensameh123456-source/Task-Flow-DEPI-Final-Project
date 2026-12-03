namespace TaskFlow.Data.Entities;

/// <summary>Time spent on a task: from a timer (EndedAt = null while it runs) or typed by hand.</summary>
public class TimeEntry
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    /// <summary>Null while the timer is still running.</summary>
    public DateTime? EndedAt { get; set; }
    public int Minutes { get; set; }
    public string? Note { get; set; }
    public bool IsManual { get; set; }
}
