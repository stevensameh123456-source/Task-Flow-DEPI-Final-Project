using TaskFlow.Data;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.DesignPatterns.Command.Interfaces;

namespace TaskFlow.Services.DesignPatterns.Command.Commands;

public class AssignTaskCommand : ICommand
{
    private readonly string? _newAssigneeId;
    private bool _captured;
    private string? _oldAssigneeId;

    public AssignTaskCommand(int taskId, string? newAssigneeId)
    {
        TaskId = taskId;
        _newAssigneeId = newAssigneeId;
    }

    public int TaskId { get; }
    public bool ChangesStatus => false;
    public string Description => _newAssigneeId == null ? "Unassign the task" : $"Assign the task to {_newAssigneeId}";

    public async Task ExecuteAsync(IUnitOfWork uow)
    {
        var task = await uow.Tasks.GetByIdAsync(TaskId) ?? throw new NotFoundException("Task not found.");
        if (!_captured) { _oldAssigneeId = task.AssigneeId; _captured = true; }
        else if (task.AssigneeId != _oldAssigneeId) throw new BusinessRuleException("Cannot redo: the task was changed by someone else since.");

        task.AssigneeId = _newAssigneeId;
        await uow.SaveChangesAsync();
    }

    public async Task UndoAsync(IUnitOfWork uow)
    {
        var task = await uow.Tasks.GetByIdAsync(TaskId) ?? throw new NotFoundException("Task not found.");
        if (task.IsArchived) throw new BusinessRuleException("Cannot undo: the task is archived.");
        if (task.AssigneeId != _newAssigneeId) throw new BusinessRuleException("Cannot undo: the task was changed by someone else since.");

        task.AssigneeId = _oldAssigneeId;
        await uow.SaveChangesAsync();
    }
}
