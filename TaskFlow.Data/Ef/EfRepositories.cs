using Microsoft.EntityFrameworkCore;
using TaskFlow.Data.Context;
using TaskFlow.Data.Entities;
using TaskFlow.Data.Repositories;

namespace TaskFlow.Data.Ef;

internal class EfWorkspaceRepository : IWorkspaceRepository
{
    private readonly AppDbContext _db;
    public EfWorkspaceRepository(AppDbContext db) => _db = db;

    public Task<Workspace?> GetWithMembersAsync(int id) =>
        _db.Workspaces.Include(w => w.Members).FirstOrDefaultAsync(w => w.Id == id);

    public Task<List<Workspace>> GetForUserAsync(string userId) =>
        _db.Workspaces.Include(w => w.Members)
            .Where(w => w.Members.Any(m => m.UserId == userId))
            .OrderBy(w => w.Name).ToListAsync();

    public Task<int> CountOwnedAsync(string userId) => _db.Workspaces.CountAsync(w => w.OwnerId == userId);

    public async Task AddAsync(Workspace workspace) => await _db.Workspaces.AddAsync(workspace);

    public void Remove(Workspace workspace) => _db.Workspaces.Remove(workspace);
}

internal class EfProjectRepository : IProjectRepository
{
    private readonly AppDbContext _db;
    public EfProjectRepository(AppDbContext db) => _db = db;

    public Task<Project?> GetWithBoardsAsync(int id) =>
        _db.Projects.Include(p => p.Boards).ThenInclude(b => b.Columns).FirstOrDefaultAsync(p => p.Id == id);

    public Task<List<Project>> GetByWorkspaceAsync(int workspaceId) =>
        _db.Projects.Include(p => p.Boards).ThenInclude(b => b.Columns)
            .Where(p => p.WorkspaceId == workspaceId).ToListAsync();

    public Task<bool> KeyExistsAsync(int workspaceId, string key) =>
        _db.Projects.AnyAsync(p => p.WorkspaceId == workspaceId && p.Key == key);

    public Task<int> CountAsync(int workspaceId) => _db.Projects.CountAsync(p => p.WorkspaceId == workspaceId);

    public async Task AddAsync(Project project) => await _db.Projects.AddAsync(project);

    public void Remove(Project project) => _db.Projects.Remove(project);
}

internal class EfTeamRepository : ITeamRepository
{
    private readonly AppDbContext _db;
    public EfTeamRepository(AppDbContext db) => _db = db;

    public Task<Team?> GetWithMembersAsync(int id) =>
        _db.Teams.Include(t => t.Members).FirstOrDefaultAsync(t => t.Id == id);

    public Task<List<Team>> GetByWorkspaceAsync(int workspaceId) =>
        _db.Teams.Include(t => t.Members).Where(t => t.WorkspaceId == workspaceId).ToListAsync();

    public Task<bool> NameExistsAsync(int workspaceId, string name) =>
        _db.Teams.AnyAsync(t => t.WorkspaceId == workspaceId && t.Name == name);

    public async Task AddAsync(Team team) => await _db.Teams.AddAsync(team);

    public void Remove(Team team) => _db.Teams.Remove(team);
}

internal class EfInvitationRepository : IInvitationRepository
{
    private readonly AppDbContext _db;
    public EfInvitationRepository(AppDbContext db) => _db = db;

    public Task<Invitation?> GetByTokenAsync(string token) =>
        _db.Invitations.FirstOrDefaultAsync(i => i.Token == token);

    public Task<Invitation?> FindPendingAsync(int workspaceId, string email) =>
        _db.Invitations.FirstOrDefaultAsync(i =>
            i.WorkspaceId == workspaceId && i.Status == InvitationStatus.Pending && i.Email == email);

    public Task<List<Invitation>> GetPendingAsync(int workspaceId) =>
        _db.Invitations.Where(i => i.WorkspaceId == workspaceId && i.Status == InvitationStatus.Pending).ToListAsync();

    public async Task AddAsync(Invitation invitation) => await _db.Invitations.AddAsync(invitation);
}

internal class EfTaskRepository : ITaskRepository
{
    private readonly AppDbContext _db;
    public EfTaskRepository(AppDbContext db) => _db = db;

    public Task<TaskItem?> GetByIdAsync(int id) => _db.TaskItems.FirstOrDefaultAsync(t => t.Id == id);

    public async Task<int?> GetWorkspaceIdAsync(int taskId)
    {
        return await (from t in _db.TaskItems
                      join p in _db.Projects on t.ProjectId equals p.Id
                      where t.Id == taskId
                      select (int?)p.WorkspaceId).FirstOrDefaultAsync();
    }

    public Task<List<TaskItem>> GetByProjectAsync(int projectId) =>
        _db.TaskItems.Where(t => t.ProjectId == projectId).OrderBy(t => t.CreatedAt).ThenBy(t => t.Id).ToListAsync();

    public Task<List<TaskItem>> GetSubtasksAsync(int parentTaskId) =>
        _db.TaskItems.Where(t => t.ParentTaskId == parentTaskId).OrderBy(t => t.CreatedAt).ThenBy(t => t.Id).ToListAsync();

    public async Task AddAsync(TaskItem task) => await _db.TaskItems.AddAsync(task);
}

internal class EfCommentRepository : ICommentRepository
{
    private readonly AppDbContext _db;
    public EfCommentRepository(AppDbContext db) => _db = db;

    public Task<Comment?> GetByIdAsync(int id) => _db.Comments.FirstOrDefaultAsync(c => c.Id == id);

    public Task<List<Comment>> GetByTaskAsync(int taskId) =>
        _db.Comments.Where(c => c.TaskItemId == taskId).OrderBy(c => c.CreatedAt).ThenBy(c => c.Id).ToListAsync();

    public async Task AddAsync(Comment comment) => await _db.Comments.AddAsync(comment);

    public void Remove(Comment comment) => _db.Comments.Remove(comment);
}

internal class EfAttachmentRepository : IAttachmentRepository
{
    private readonly AppDbContext _db;
    public EfAttachmentRepository(AppDbContext db) => _db = db;

    public Task<Attachment?> GetByIdAsync(int id) => _db.Attachments.FirstOrDefaultAsync(a => a.Id == id);

    public Task<List<Attachment>> GetByTaskAsync(int taskId) =>
        _db.Attachments.Where(a => a.TaskItemId == taskId).OrderBy(a => a.UploadedAt).ThenBy(a => a.Id).ToListAsync();

    public async Task AddAsync(Attachment attachment) => await _db.Attachments.AddAsync(attachment);

    public void Remove(Attachment attachment) => _db.Attachments.Remove(attachment);
}

internal class EfTimeEntryRepository : ITimeEntryRepository
{
    private readonly AppDbContext _db;
    public EfTimeEntryRepository(AppDbContext db) => _db = db;

    public Task<TimeEntry?> GetByIdAsync(int id) => _db.TimeEntries.FirstOrDefaultAsync(e => e.Id == id);

    public Task<TimeEntry?> GetRunningAsync(string userId) =>
        _db.TimeEntries.FirstOrDefaultAsync(e => e.UserId == userId && e.EndedAt == null);

    public Task<List<TimeEntry>> GetByTaskAsync(int taskId) =>
        _db.TimeEntries.Where(e => e.TaskItemId == taskId).OrderBy(e => e.StartedAt).ThenBy(e => e.Id).ToListAsync();

    public Task<List<TimeEntry>> GetByProjectAsync(int projectId)
    {
        var taskIds = _db.TaskItems.Where(t => t.ProjectId == projectId).Select(t => t.Id);
        return _db.TimeEntries.Where(e => taskIds.Contains(e.TaskItemId)).ToListAsync();
    }

    public async Task<int> SumMinutesOnDateAsync(string userId, DateTime date)
    {
        var day = date.Date;
        var next = day.AddDays(1);
        return await _db.TimeEntries
            .Where(e => e.UserId == userId && e.EndedAt != null && e.StartedAt >= day && e.StartedAt < next)
            .SumAsync(e => e.Minutes);
    }

    public async Task AddAsync(TimeEntry entry) => await _db.TimeEntries.AddAsync(entry);

    public void Remove(TimeEntry entry) => _db.TimeEntries.Remove(entry);
}

internal class EfNotificationRepository : INotificationRepository
{
    private readonly AppDbContext _db;
    public EfNotificationRepository(AppDbContext db) => _db = db;

    public Task<List<Notification>> GetByUserAsync(string userId) =>
        _db.Notifications.Where(n => n.UserId == userId).ToListAsync();

    public async Task AddAsync(Notification notification) => await _db.Notifications.AddAsync(notification);
}
