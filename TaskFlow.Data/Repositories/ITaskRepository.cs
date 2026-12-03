using TaskFlow.Data.Entities;

namespace TaskFlow.Data.Repositories;

public interface ITaskRepository
{
    Task<TaskItem?> GetByIdAsync(int id);
    /// <summary>The workspace the task belongs to (task -> project -> workspace). Needed for every permission check.</summary>
    Task<int?> GetWorkspaceIdAsync(int taskId);
    /// <summary>All tasks of the project (archived ones included, the caller filters). Used by the dashboard.</summary>
    Task<List<TaskItem>> GetByProjectAsync(int projectId);
    /// <summary>The direct subtasks of a task.</summary>
    Task<List<TaskItem>> GetSubtasksAsync(int parentTaskId);
    Task AddAsync(TaskItem task);
}
