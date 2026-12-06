using TaskFlow.Data.Entities;

namespace TaskFlow.Services.DesignPatterns.State.States;

/// <summary>Review goes to Done (approved) or back to In Progress (needs changes).</summary>
public sealed class ReviewState : TaskStateBase
{
    public override WorkStatus Status => WorkStatus.Review;
    public override IReadOnlyCollection<WorkStatus> AllowedNext { get; } = new[] { WorkStatus.Done, WorkStatus.InProgress };
}
