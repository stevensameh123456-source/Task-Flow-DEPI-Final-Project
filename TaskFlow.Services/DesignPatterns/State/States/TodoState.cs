using TaskFlow.Data.Entities;

namespace TaskFlow.Services.DesignPatterns.State.States;

/// <summary>To Do can only go to In Progress (work cannot jump straight to Review or Done).</summary>
public sealed class TodoState : TaskStateBase
{
    public override WorkStatus Status => WorkStatus.ToDo;
    public override IReadOnlyCollection<WorkStatus> AllowedNext { get; } = new[] { WorkStatus.InProgress };
}
