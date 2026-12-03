using TaskFlow.Data.Entities;

namespace TaskFlow.Services.DesignPatterns.State.Interfaces;

/// <summary>
/// STATE PATTERN: every status of a task is an object that knows
///  - which statuses a task may go to next,
///  - what must happen when a task enters or leaves it.
/// </summary>
public interface ITaskState
{
    WorkStatus Status { get; }
    IReadOnlyCollection<WorkStatus> AllowedNext { get; }
    bool CanMoveTo(WorkStatus next);
    void OnEnter(TaskItem task);
    void OnExit(TaskItem task);
}
