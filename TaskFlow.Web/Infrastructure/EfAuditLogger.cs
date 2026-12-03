using TaskFlow.Data.Context;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;

namespace TaskFlow.Web.Infrastructure;

public sealed class EfAuditLogger : IAuditLogger
{
    private readonly AppDbContext _db;
    public EfAuditLogger(AppDbContext db) => _db = db;
    public async Task LogAsync(string userId, string action, string entityType, int? entityId, string? details = null, int? workspaceId = null)
    {
        _db.ActivityLogs.Add(new ActivityLog { UserId = userId, Action = action, EntityType = entityType,
            EntityId = entityId, Details = details, WorkspaceId = workspaceId, CreatedAtUtc = DateTime.UtcNow });
        await _db.SaveChangesAsync();
    }
}
