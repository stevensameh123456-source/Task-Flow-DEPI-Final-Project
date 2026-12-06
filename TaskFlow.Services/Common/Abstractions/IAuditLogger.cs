namespace TaskFlow.Services.Common.Abstractions;

/// <summary>
/// Records "who did what" (the activity log). Member 1 / member 5 implement it with the ActivityLogs table (week 3);
/// until then the null version below does nothing.
/// </summary>
public interface IAuditLogger
{
    Task LogAsync(string userId, string action, string entityType, int? entityId, string? details = null, int? workspaceId = null);
}

public class NullAuditLogger : IAuditLogger
{
    public Task LogAsync(string userId, string action, string entityType, int? entityId, string? details = null, int? workspaceId = null) =>
        Task.CompletedTask;
}
