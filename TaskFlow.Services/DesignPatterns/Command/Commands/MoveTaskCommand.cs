using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.DesignPatterns.Command.Interfaces;
using TaskFlow.Services.DesignPatterns.State;

namespace TaskFlow.Services.DesignPatterns.Command.Commands;

/// <summary>Moves a task to another status through the State pattern. Undo puts back the old status AND the dates it touched.</summary>
public class MoveTaskCommand : ICommand
{
    private readonly WorkStatus _newStatus;
    private bool _captured;
    private WorkStatus _oldStatus;
    private DateTime? _oldStart, _oldCompleted;

    public MoveTaskCommand(int taskId, WorkStatus newStatus)
    {
        TaskId = taskId;
        _newStatus = newStatus;
    }

    public int TaskId { get; }
    public WorkStatus TargetStatus => _newStatus;
    public string Description => $"Change status to {_newStatus}";
    public bool ChangesStatus => true;

    public async Task ExecuteAsync(IUnitOfWork uow)
    {
        var task = await uow.Tasks.GetByIdAsync(TaskId) ?? throw new NotFoundException("Task not found.");
        if (!_captured)
        {
            _oldStatus = task.Status; _oldStart = task.StartDate; _oldCompleted = task.CompletedAt;
            _captured = true;
        }
        else if (task.Status != _oldStatus)   // this is a redo: the task must still be where it was before
        {
            throw new BusinessRuleException("Cannot redo: the task was changed by someone else since.");
        }
        TaskStateContext.Transition(task, _newStatus);
        await uow.SaveChangesAsync();
    }

    public async Task UndoAsync(IUnitOfWork uow)
    {
        var task = await uow.Tasks.GetByIdAsync(TaskId) ?? throw new NotFoundException("Task not found.");
        if (task.IsArchived) throw new BusinessRuleException("Cannot undo: the task is archived.");
        if (task.Status != _newStatus)        // somebody else moved it in the meantime: do not overwrite his work
            throw new BusinessRuleException("Cannot undo: the task was changed by someone else since.");

        task.Status = _oldStatus;             // a state that was valid before: no validation needed
        task.StartDate = _oldStart;
        task.CompletedAt = _oldCompleted;
        await uow.SaveChangesAsync();
    }
}
