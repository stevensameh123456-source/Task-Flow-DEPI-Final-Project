using TaskFlow.Data.Entities;

namespace TaskFlow.Services.DesignPatterns.State.States;

/// <summary>Done can only be re-opened (back to In Progress). Entering Done stamps CompletedAt, leaving it clears it.</summary>
public sealed class DoneState : TaskStateBase
{
    public override WorkStatus Status => WorkStatus.Done;
    public override IReadOnlyCollection<WorkStatus> AllowedNext { get; } = new[] { WorkStatus.InProgress };

    public override void OnEnter(TaskItem task) => task.CompletedAt = DateTime.UtcNow;
    public override void OnExit(TaskItem task) => task.CompletedAt = null;
}
