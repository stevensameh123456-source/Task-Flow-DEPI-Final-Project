namespace TaskFlow.Services.Common.Abstractions;

/// <summary>What happened to a task. Member 3 listens to it to push the change to everybody's screen.</summary>
public record TaskChangedEvent(int WorkspaceId, int ProjectId, int TaskId, string Kind, string UserId, string? Detail);

/// <summary>
/// The hook for real-time updates. Member 2 calls it after every change; member 3 implements it with SignalR.
/// Until then the null version below does nothing.
/// </summary>
public interface ITaskChangeNotifier
{
    Task NotifyAsync(TaskChangedEvent change);
}

public class NullTaskChangeNotifier : ITaskChangeNotifier
{
    public Task NotifyAsync(TaskChangedEvent change) => Task.CompletedTask;
}
