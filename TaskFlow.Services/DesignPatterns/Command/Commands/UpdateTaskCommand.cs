using TaskFlow.Data;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.DesignPatterns.Command.Interfaces;

namespace TaskFlow.Services.DesignPatterns.Command.Commands;

/// <summary>Changes the deadline of a task (null removes it). Undo puts the old deadline back.</summary>
public class UpdateTaskCommand : ICommand
{
    private readonly DateTime? _newDueDate;
    private bool _captured;
    private DateTime? _oldDueDate;

    public UpdateTaskCommand(int taskId, DateTime? newDueDate)
    {
        TaskId = taskId;
        _newDueDate = newDueDate?.Date;
    }

    public int TaskId { get; }
    public bool ChangesStatus => false;
    public string Description => _newDueDate == null ? "Remove the deadline" : $"Change the deadline to {_newDueDate:yyyy-MM-dd}";

    public async Task ExecuteAsync(IUnitOfWork uow)
    {
        var task = await uow.Tasks.GetByIdAsync(TaskId) ?? throw new NotFoundException("Task not found.");
        if (!_captured) { _oldDueDate = task.DueDate; _captured = true; }
        else if (task.DueDate != _oldDueDate) throw new BusinessRuleException("Cannot redo: the task was changed by someone else since.");

        task.DueDate = _newDueDate;
        await uow.SaveChangesAsync();
    }

    public async Task UndoAsync(IUnitOfWork uow)
    {
        var task = await uow.Tasks.GetByIdAsync(TaskId) ?? throw new NotFoundException("Task not found.");
        if (task.IsArchived) throw new BusinessRuleException("Cannot undo: the task is archived.");
        if (task.DueDate != _newDueDate) throw new BusinessRuleException("Cannot undo: the task was changed by someone else since.");

        task.DueDate = _oldDueDate;
        await uow.SaveChangesAsync();
    }
}
