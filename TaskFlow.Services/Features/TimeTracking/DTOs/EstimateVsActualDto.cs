namespace TaskFlow.Services.Features.TimeTracking.DTOs;

/// <summary>Estimated versus actual time of ONE task. Difference = actual - estimated (positive = over).</summary>
public class EstimateVsActualDto
{
    public int TaskId { get; set; }
    public int? EstimatedMinutes { get; set; }
    public int ActualMinutes { get; set; }
    public int? DifferenceMinutes { get; set; }
    public double? PercentUsed { get; set; }
    public TimeStatus Status { get; set; }
    public List<UserTimeDto> PerUser { get; set; } = new();
}
