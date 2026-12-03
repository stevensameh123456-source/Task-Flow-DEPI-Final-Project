using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.DesignPatterns.State.Interfaces;
using TaskFlow.Services.DesignPatterns.State.States;

namespace TaskFlow.Services.DesignPatterns.State;

/// <summary>The ONLY place that changes the status of a task. Nobody sets task.Status directly.</summary>
public static class TaskStateContext
{
    private static readonly WorkStatus[] Flow = { WorkStatus.ToDo, WorkStatus.InProgress, WorkStatus.Review, WorkStatus.Done };

    private static readonly Dictionary<WorkStatus, ITaskState> States = new ITaskState[]
    {
        new TodoState(), new InProgressState(), new ReviewState(), new DoneState()
    }.ToDictionary(s => s.Status);

    public static ITaskState For(WorkStatus status) => States[status];

    public static IReadOnlyCollection<WorkStatus> AllowedNext(TaskItem task) => For(task.Status).AllowedNext;

    /// <summary>One validated step. Throws InvalidStatusTransitionException when the workflow does not allow it.</summary>
    public static void Transition(TaskItem task, WorkStatus next)
    {
        var current = For(task.Status);
        if (task.Status == next || !current.CanMoveTo(next))
            throw new InvalidStatusTransitionException(task.Status, next);

        current.OnExit(task);
        task.Status = next;
        For(next).OnEnter(task);
    }

    /// <summary>Walks forward step by step (To Do, In Progress, Review, Done) until the target. Used by the automation rules.</summary>
    public static void AdvanceTo(TaskItem task, WorkStatus target)
    {
        var from = Array.IndexOf(Flow, task.Status);
        var to = Array.IndexOf(Flow, target);
        if (to <= from) throw new InvalidStatusTransitionException(task.Status, target);
        for (var i = from + 1; i <= to; i++) Transition(task, Flow[i]);
    }
}
