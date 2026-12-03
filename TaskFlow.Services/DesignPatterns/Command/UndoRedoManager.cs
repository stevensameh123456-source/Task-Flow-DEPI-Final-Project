using TaskFlow.Services.DesignPatterns.Command.Commands;
using TaskFlow.Data;
using TaskFlow.Services.DesignPatterns.Command.Interfaces;
using TaskFlow.Services.Features.Permissions.Policies;
using TaskFlow.Services.Features.TaskWorkflow.DTOs;
using TaskFlow.Services.Features.Tasks.Services;

namespace TaskFlow.Services.DesignPatterns.Command;

/// <summary>Per request (scoped) it brings the unit of work; the histories themselves live in the singleton store.</summary>
public class UndoRedoManager : IUndoRedoManager
{
    private static readonly IReadOnlyList<string> NoAutomation = Array.Empty<string>();

    private readonly IUnitOfWork _uow;
    private readonly TaskAccess _access;
    private readonly ICommandHistoryStore _store;

    public UndoRedoManager(IUnitOfWork uow, TaskAccess access, ICommandHistoryStore store)
    {
        _uow = uow;
        _access = access;
        _store = store;
    }

    public Task ExecuteAsync(string userId, ICommand command) => _store.GetFor(userId).ExecuteAsync(command, _uow);

    public async Task<UndoRedoResultDto?> UndoAsync(string userId)
    {
        var history = _store.GetFor(userId);
        var next = history.PeekUndo();
        if (next == null) return null;

        // the person may have lost his rights since he did the action: check again, now
        var (task, _, _) = await _access.RequireAsync(next.TaskId, userId, Permission.EditTasks);
        if (task.Status is TaskFlow.Data.Entities.WorkStatus.Review or TaskFlow.Data.Entities.WorkStatus.Done)
            throw new TaskFlow.Services.Common.Exceptions.BusinessRuleException("Undo is disabled while a task is awaiting review or has been approved.");
        var description = await history.UndoAsync(_uow);
        return description == null ? null : new UndoRedoResultDto { Description = description, TaskId = next.TaskId, StatusChanged = next.ChangesStatus, AppliedAutomations = NoAutomation };
    }

    public async Task<UndoRedoResultDto?> RedoAsync(string userId)
    {
        var history = _store.GetFor(userId);
        var next = history.PeekRedo();
        if (next == null) return null;

        var (task, _, _) = await _access.RequireAsync(next.TaskId, userId, Permission.EditTasks);
        if (task.Status is TaskFlow.Data.Entities.WorkStatus.Review or TaskFlow.Data.Entities.WorkStatus.Done)
            throw new TaskFlow.Services.Common.Exceptions.BusinessRuleException("Redo is disabled while a task is awaiting review or has been approved.");
        if (next is MoveTaskCommand move && move.TargetStatus is TaskFlow.Data.Entities.WorkStatus.Review or TaskFlow.Data.Entities.WorkStatus.Done)
            throw new TaskFlow.Services.Common.Exceptions.BusinessRuleException("Redo cannot submit or approve a task outside the review workflow.");
        var description = await history.RedoAsync(_uow);
        return description == null ? null : new UndoRedoResultDto { Description = description, TaskId = next.TaskId, StatusChanged = next.ChangesStatus, AppliedAutomations = NoAutomation };
    }

    public bool CanUndo(string userId) => _store.GetFor(userId).CanUndo;
    public bool CanRedo(string userId) => _store.GetFor(userId).CanRedo;
    public string? NextUndoDescription(string userId) => _store.GetFor(userId).PeekUndo()?.Description;
    public string? NextRedoDescription(string userId) => _store.GetFor(userId).PeekRedo()?.Description;
}
