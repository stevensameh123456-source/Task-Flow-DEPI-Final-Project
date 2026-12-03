using System.Collections.Concurrent;

namespace TaskFlow.Services.DesignPatterns.Command;

/// <summary>One history per user, kept in memory for the life of the application (registered as a singleton).</summary>
public interface ICommandHistoryStore
{
    CommandHistory GetFor(string userId);
}

public class CommandHistoryStore : ICommandHistoryStore
{
    private readonly ConcurrentDictionary<string, CommandHistory> _histories = new();
    public CommandHistory GetFor(string userId) => _histories.GetOrAdd(userId, _ => new CommandHistory());
}
