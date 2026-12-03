using TaskFlow.Data.Entities;

namespace TaskFlow.Data.Repositories;

public interface ITimeEntryRepository
{
    Task<TimeEntry?> GetByIdAsync(int id);
    /// <summary>The timer of this user that is running now (EndedAt = null), if any.</summary>
    Task<TimeEntry?> GetRunningAsync(string userId);
    Task<List<TimeEntry>> GetByTaskAsync(int taskId);
    /// <summary>Every entry on every task of the project (for the dashboard).</summary>
    Task<List<TimeEntry>> GetByProjectAsync(int projectId);
    /// <summary>Minutes this user already logged on that calendar day (finished entries only).</summary>
    Task<int> SumMinutesOnDateAsync(string userId, DateTime date);
    Task AddAsync(TimeEntry entry);
    void Remove(TimeEntry entry);
}
