namespace TaskFlow.Services.Features.TimeTracking.DTOs;

public class TimeEntryResponseDto
{
    public int Id { get; set; }
    public int TaskItemId { get; set; }
    public string UserId { get; set; } = "";
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public int Minutes { get; set; }
    public string? Note { get; set; }
    public bool IsManual { get; set; }
}
