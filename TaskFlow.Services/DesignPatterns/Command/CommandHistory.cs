using TaskFlow.Data;
using TaskFlow.Services.DesignPatterns.Command.Interfaces;

namespace TaskFlow.Services.DesignPatterns.Command;

/// <summary>The two stacks of ONE user: what can be undone, and what can be redone.</summary>
public class CommandHistory
{
    public const int MaxDepth = 50;
    private readonly List<ICommand> _undo = new();
    private readonly List<ICommand> _redo = new();
    private readonly object _lock = new();

    public bool CanUndo { get { lock (_lock) return _undo.Count > 0; } }
    public bool CanRedo { get { lock (_lock) return _redo.Count > 0; } }
    public ICommand? PeekUndo() { lock (_lock) return _undo.Count == 0 ? null : _undo[^1]; }
    public ICommand? PeekRedo() { lock (_lock) return _redo.Count == 0 ? null : _redo[^1]; }

    /// <summary>Runs the command. Only if it succeeded it enters the history. A new action clears the redo stack.</summary>
    public async Task ExecuteAsync(ICommand command, IUnitOfWork uow)
    {
        await command.ExecuteAsync(uow);
        lock (_lock)
        {
            _undo.Add(command);
            if (_undo.Count > MaxDepth) _undo.RemoveAt(0); // the oldest step is forgotten
            _redo.Clear();
        }
    }

    /// <returns>The description of what was undone, or null when there was nothing to undo.</returns>
    public async Task<string?> UndoAsync(IUnitOfWork uow)
    {
        ICommand command;
        lock (_lock)
        {
            if (_undo.Count == 0) return null;
            command = _undo[^1];
            _undo.RemoveAt(_undo.Count - 1);
        }
        try { await command.UndoAsync(uow); }
        catch { lock (_lock) _undo.Add(command); throw; } // it stays in the history, so the user can try again later
        lock (_lock) _redo.Add(command);
        return command.Description;
    }

    public async Task<string?> RedoAsync(IUnitOfWork uow)
    {
        ICommand command;
        lock (_lock)
        {
            if (_redo.Count == 0) return null;
            command = _redo[^1];
            _redo.RemoveAt(_redo.Count - 1);
        }
        try { await command.ExecuteAsync(uow); }
        catch { lock (_lock) _redo.Add(command); throw; }
        lock (_lock) _undo.Add(command);
        return command.Description;
    }
}
