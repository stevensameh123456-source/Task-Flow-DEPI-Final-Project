namespace TaskFlow.Services.Features.Analytics.DTOs;

/// <summary>Everything the project dashboard needs, ready for Chart.js (member 5 only draws it).</summary>
public class AnalyticsResponseDto
{
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = "";
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int EstimatedMinutes { get; set; }
    public int LoggedMinutes { get; set; }
    public StatusBreakdownDto Status { get; set; } = new();
    public List<WorkloadDto> Workload { get; set; } = new();
    public List<BurndownDataDto> Burndown { get; set; } = new();
    public List<BurnupDataDto> Burnup { get; set; } = new();
}
