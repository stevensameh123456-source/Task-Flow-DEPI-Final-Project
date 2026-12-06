using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.TaskWorkflow.DTOs;
using TaskFlow.Services.Features.Tasks.DTOs;

namespace TaskFlow.Services.Features.TaskWorkflow.Interfaces;

/// <summary>What the Kanban page calls. Every change is a command (so it can be undone) and runs the automation rules.</summary>
public interface ITaskWorkflowService
{
    Task<WorkflowResultDto> ChangeStatusAsync(int taskId, string userId, ChangeStatusDto dto);
    /// <summary>The assignee must be a workspace member with the role Member, Admin or Owner (a Viewer cannot work on tasks).</summary>
    Task<TaskResponseDto> AssignAsync(int taskId, string userId, AssignTaskDto dto);
    /// <summary>A null deadline removes it. A deadline cannot be before the start date.</summary>
    Task<TaskResponseDto> ChangeDeadlineAsync(int taskId, string userId, UpdateDeadlineDto dto);
    /// <summary>The statuses the task may go to now. The UI uses it to enable or disable the columns while dragging.</summary>
    Task<IReadOnlyCollection<WorkStatus>> GetAllowedNextAsync(int taskId, string userId);

    // ---- undo / redo (the buttons of the toolbar)
    Task<UndoRedoResultDto?> UndoAsync(string userId);
    Task<UndoRedoResultDto?> RedoAsync(string userId);
    bool CanUndo(string userId);
    bool CanRedo(string userId);
    string? NextUndoDescription(string userId);
    string? NextRedoDescription(string userId);
}
