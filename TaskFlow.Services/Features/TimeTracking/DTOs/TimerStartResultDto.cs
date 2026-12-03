namespace TaskFlow.Services.Features.TimeTracking.DTOs;

/// <summary>When another timer was running it was stopped first, and is returned here so the UI can say so.</summary>
public class TimerStartResultDto
{
    public TimeEntryResponseDto Started { get; set; } = new();
    public TimeEntryResponseDto? Stopped { get; set; }
}
