using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Permissions.Policies;

/// <summary>Business responsibilities attached to a job title. Workspace membership is still required separately.</summary>
public static class JobRolePolicy
{
    public static bool CanReviewTasks(JobRole role) => role == JobRole.TeamLeader;


    public static bool CanViewEmployeePerformance(JobRole role) =>
        role is JobRole.HR or JobRole.ProjectManager or JobRole.CEO;
}
