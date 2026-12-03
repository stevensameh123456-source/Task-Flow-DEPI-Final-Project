namespace TaskFlow.Services.Features.Analytics.DTOs;

/// <summary>Delivery indicators and a transparent 0-100 contribution score for a workspace member.</summary>
public class EmployeePerformanceDto
{
    public string UserId { get; set; } = "";
    public string Name { get; set; } = "";
    public int Assigned { get; set; }
    public int Open { get; set; }
    public int Done { get; set; }
    public int Overdue { get; set; }
    public int LoggedMinutes { get; set; }
    public int OnTimePercent { get; set; }
    public int CompletionPercent { get; set; }
    public int PerformanceScore { get; set; }
}
