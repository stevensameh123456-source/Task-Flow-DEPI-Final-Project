namespace TaskFlow.Services.Features.TaskWorkflow.Interfaces;

/// <summary>Single approval gate owned by the Team Leader assigned to the task's team.</summary>
public interface ITaskApprovalService
{
    Task<bool> CanReviewAsync(int taskId, string userId);
    Task DecideAsync(int taskId, string userId, bool accept, string? feedback);
}
