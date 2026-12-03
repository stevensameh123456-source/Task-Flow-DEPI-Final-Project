using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Analytics.DTOs;

/// <summary>PIE chart: how many tasks in each status (all 4 statuses are present, even with 0) + the totals.</summary>
public class StatusBreakdownDto
{
    public Dictionary<WorkStatus, int> Counts { get; set; } = new();
    public int Total { get; set; }
    public int Done { get; set; }
    public double CompletionPercent { get; set; }
    public int Overdue { get; set; }
    public int UnassignedOpen { get; set; }
}
