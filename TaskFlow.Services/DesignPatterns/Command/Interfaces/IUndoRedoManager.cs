using TaskFlow.Services.Features.TaskWorkflow.DTOs;

namespace TaskFlow.Services.DesignPatterns.Command.Interfaces;

public interface IUndoRedoManager
{
    /// <summary>Runs the command for this user and records it so it can be undone.</summary>
    Task ExecuteAsync(string userId, ICommand command);
    /// <summary>Undoes the last action of this user. Null when there is nothing to undo.</summary>
    Task<UndoRedoResultDto?> UndoAsync(string userId);
    Task<UndoRedoResultDto?> RedoAsync(string userId);
    bool CanUndo(string userId);
    bool CanRedo(string userId);
    /// <summary>The text for the Undo button ("Change status to Done"), or null.</summary>
    string? NextUndoDescription(string userId);
    string? NextRedoDescription(string userId);
}
