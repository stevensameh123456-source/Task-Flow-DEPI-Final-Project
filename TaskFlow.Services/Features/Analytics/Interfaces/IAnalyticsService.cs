using TaskFlow.Services.Features.Analytics.DTOs;

namespace TaskFlow.Services.Features.Analytics.Interfaces;

public interface IAnalyticsService
{
    /// <summary>
    /// The numbers of the project dashboard: completion rate, pie, workload bars, burndown and burnup.
    /// Default range = the last 14 days; a range is at most 366 days. Everybody who can see the project can read it.
    /// </summary>
    Task<AnalyticsResponseDto> GetProjectAnalyticsAsync(int projectId, string userId, DateTime? from = null, DateTime? to = null);

    /// <summary>How the people of a workspace deliver (Admins and the Owner only).</summary>
    Task<List<EmployeePerformanceDto>> GetEmployeePerformanceAsync(int workspaceId, string userId);
}
