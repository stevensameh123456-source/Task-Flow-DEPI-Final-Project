using TaskFlow.Data.Entities;

namespace TaskFlow.Services.DesignPatterns.State.States;

/// <summary>In Progress goes to Review, or back to To Do. The first time work starts, the start date is stamped.</summary>
public sealed class InProgressState : TaskStateBase
{
    public override WorkStatus Status => WorkStatus.InProgress;
    public override IReadOnlyCollection<WorkStatus> AllowedNext { get; } = new[] { WorkStatus.Review, WorkStatus.ToDo };

    public override void OnEnter(TaskItem task) => task.StartDate ??= DateTime.UtcNow;
}
