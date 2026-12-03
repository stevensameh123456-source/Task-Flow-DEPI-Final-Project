using TaskFlow.Data.Entities;
using TaskFlow.Services.DesignPatterns.State.Interfaces;

namespace TaskFlow.Services.DesignPatterns.State.States;

public abstract class TaskStateBase : ITaskState
{
    public abstract WorkStatus Status { get; }
    public abstract IReadOnlyCollection<WorkStatus> AllowedNext { get; }

    public bool CanMoveTo(WorkStatus next) => AllowedNext.Contains(next);

    public virtual void OnEnter(TaskItem task) { }
    public virtual void OnExit(TaskItem task) { }
}
