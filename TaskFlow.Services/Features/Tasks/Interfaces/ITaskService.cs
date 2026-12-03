using TaskFlow.Services.Features.Tasks.DTOs;

namespace TaskFlow.Services.Features.Tasks.Interfaces;

/// <summary>Create / read / edit tasks. (The status, the assignee and the deadline change in ITaskWorkflowService.)</summary>
public interface ITaskService
{
    Task<TaskResponseDto> CreateAsync(int projectId, string userId, CreateTaskDto dto);
    Task<TaskResponseDto> GetAsync(int taskId, string userId);
    Task<List<TaskResponseDto>> GetByProjectAsync(int projectId, string userId, bool includeArchived = false);
    Task<List<TaskResponseDto>> GetSubtasksAsync(int taskId, string userId);
    Task<TaskResponseDto> UpdateAsync(int taskId, string userId, UpdateTaskDto dto);
    Task SetArchivedAsync(int taskId, string userId, bool archived);
    Task UpdateScheduleAsync(int taskId, string userId, DateTime startDate, DateTime dueDate);
}
