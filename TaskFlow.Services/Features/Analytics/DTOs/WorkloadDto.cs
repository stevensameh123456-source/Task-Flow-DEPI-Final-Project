namespace TaskFlow.Services.Features.Analytics.DTOs;

/// <summary>BAR chart: the work of one person.</summary>
public class WorkloadDto
{
    public string UserId { get; set; } = "";
    public string Name { get; set; } = "";
    public int OpenTasks { get; set; }
    public int DoneTasks { get; set; }
    public int OverdueTasks { get; set; }
    public int OpenEstimatedMinutes { get; set; }
    public int LoggedMinutes { get; set; }
}
