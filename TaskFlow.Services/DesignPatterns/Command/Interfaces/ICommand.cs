using TaskFlow.Data;

namespace TaskFlow.Services.DesignPatterns.Command.Interfaces;

/// <summary>
/// COMMAND PATTERN: an action that can be done and undone.
/// A command keeps only plain data (ids and the old values). The unit of work is given when it runs,
/// so a command that sits in the history never holds a database connection that was already closed.
/// </summary>
public interface ICommand
{
    int TaskId { get; }
    string Description { get; }
    /// <summary>True when the command changes the status of the task. After an undo/redo of such a command the automation rules look at the task again.</summary>
    bool ChangesStatus { get; }
    Task ExecuteAsync(IUnitOfWork uow);
    Task UndoAsync(IUnitOfWork uow);
}
