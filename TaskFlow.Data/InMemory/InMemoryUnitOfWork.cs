using TaskFlow.Data.Entities;
using TaskFlow.Data.Repositories;

namespace TaskFlow.Data.InMemory;

/// <summary>
/// STAND-IN for member 1's Entity Framework implementation: everything lives in lists.
/// It lets member 2 write and test the business logic before the real database exists.
/// </summary>
public class InMemoryUnitOfWork : IUnitOfWork
{
    private readonly List<Workspace> _workspaces = new();
    private readonly List<Project> _projects = new();
    private readonly List<Team> _teams = new();
    private readonly List<Invitation> _invitations = new();
    private readonly List<TaskItem> _tasks = new();
    private readonly List<Comment> _comments = new();
    private readonly List<Attachment> _attachments = new();
    private readonly List<TimeEntry> _timeEntries = new();
    private readonly List<Notification> _notifications = new();
    private readonly Dictionary<string, int> _ids = new();

    public InMemoryUnitOfWork()
    {
        Workspaces = new InMemoryWorkspaceRepository(_workspaces);
        Projects = new InMemoryProjectRepository(_projects);
        Teams = new InMemoryTeamRepository(_teams);
        Invitations = new InMemoryInvitationRepository(_invitations);
        Tasks = new InMemoryTaskRepository(_tasks, _projects);
        Comments = new InMemoryCommentRepository(_comments);
        Attachments = new InMemoryAttachmentRepository(_attachments);
        TimeEntries = new InMemoryTimeEntryRepository(_timeEntries, _tasks);
        Notifications = new InMemoryNotificationRepository(_notifications);
    }

    public IWorkspaceRepository Workspaces { get; }
    public IProjectRepository Projects { get; }
    public ITeamRepository Teams { get; }
    public IInvitationRepository Invitations { get; }
    public ITaskRepository Tasks { get; }
    public ICommentRepository Comments { get; }
    public IAttachmentRepository Attachments { get; }
    public ITimeEntryRepository TimeEntries { get; }
    public INotificationRepository Notifications { get; }

    /// <summary>What the database does on SaveChanges: gives ids to the new rows and fills the foreign keys.</summary>
    public Task<int> SaveChangesAsync()
    {
        foreach (var w in _workspaces)
        {
            Assign(w, x => x.Id, (x, v) => x.Id = v, "workspace");
            foreach (var m in w.Members)
            {
                m.WorkspaceId = w.Id;
                Assign(m, x => x.Id, (x, v) => x.Id = v, "workspaceMember");
            }
        }
        foreach (var p in _projects)
        {
            Assign(p, x => x.Id, (x, v) => x.Id = v, "project");
            foreach (var b in p.Boards)
            {
                b.ProjectId = p.Id;
                Assign(b, x => x.Id, (x, v) => x.Id = v, "board");
                foreach (var c in b.Columns)
                {
                    c.BoardId = b.Id;
                    Assign(c, x => x.Id, (x, v) => x.Id = v, "column");
                }
            }
        }
        foreach (var t in _teams)
        {
            Assign(t, x => x.Id, (x, v) => x.Id = v, "team");
            foreach (var m in t.Members)
            {
                m.TeamId = t.Id;
                Assign(m, x => x.Id, (x, v) => x.Id = v, "teamMember");
            }
        }
        foreach (var i in _invitations) Assign(i, x => x.Id, (x, v) => x.Id = v, "invitation");
        foreach (var t in _tasks) Assign(t, x => x.Id, (x, v) => x.Id = v, "task");
        foreach (var c in _comments) Assign(c, x => x.Id, (x, v) => x.Id = v, "comment");
        foreach (var a in _attachments) Assign(a, x => x.Id, (x, v) => x.Id = v, "attachment");
        foreach (var e in _timeEntries) Assign(e, x => x.Id, (x, v) => x.Id = v, "timeEntry");
        foreach (var n in _notifications) Assign(n, x => x.Id, (x, v) => x.Id = v, "notification");
        return Task.FromResult(0);
    }

    private void Assign<T>(T entity, Func<T, int> get, Action<T, int> set, string kind)
    {
        if (get(entity) != 0) return;
        _ids[kind] = _ids.GetValueOrDefault(kind) + 1;
        set(entity, _ids[kind]);
    }
}

internal class InMemoryWorkspaceRepository : IWorkspaceRepository
{
    private readonly List<Workspace> _items;
    public InMemoryWorkspaceRepository(List<Workspace> items) => _items = items;

    public Task<Workspace?> GetWithMembersAsync(int id) => Task.FromResult(_items.FirstOrDefault(w => w.Id == id));
    public Task<List<Workspace>> GetForUserAsync(string userId) =>
        Task.FromResult(_items.Where(w => w.Members.Any(m => m.UserId == userId)).ToList());
    public Task<int> CountOwnedAsync(string userId) => Task.FromResult(_items.Count(w => w.OwnerId == userId));
    public Task AddAsync(Workspace workspace) { _items.Add(workspace); return Task.CompletedTask; }
    public void Remove(Workspace workspace) => _items.Remove(workspace);
}

internal class InMemoryProjectRepository : IProjectRepository
{
    private readonly List<Project> _items;
    public InMemoryProjectRepository(List<Project> items) => _items = items;

    public Task<Project?> GetWithBoardsAsync(int id) => Task.FromResult(_items.FirstOrDefault(p => p.Id == id));
    public Task<List<Project>> GetByWorkspaceAsync(int workspaceId) =>
        Task.FromResult(_items.Where(p => p.WorkspaceId == workspaceId).ToList());
    public Task<bool> KeyExistsAsync(int workspaceId, string key) =>
        Task.FromResult(_items.Any(p => p.WorkspaceId == workspaceId && string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase)));
    public Task<int> CountAsync(int workspaceId) => Task.FromResult(_items.Count(p => p.WorkspaceId == workspaceId));
    public Task AddAsync(Project project) { _items.Add(project); return Task.CompletedTask; }
    public void Remove(Project project) => _items.Remove(project);
}

internal class InMemoryTeamRepository : ITeamRepository
{
    private readonly List<Team> _items;
    public InMemoryTeamRepository(List<Team> items) => _items = items;

    public Task<Team?> GetWithMembersAsync(int id) => Task.FromResult(_items.FirstOrDefault(t => t.Id == id));
    public Task<List<Team>> GetByWorkspaceAsync(int workspaceId) =>
        Task.FromResult(_items.Where(t => t.WorkspaceId == workspaceId).ToList());
    public Task<bool> NameExistsAsync(int workspaceId, string name) =>
        Task.FromResult(_items.Any(t => t.WorkspaceId == workspaceId && string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)));
    public Task AddAsync(Team team) { _items.Add(team); return Task.CompletedTask; }
    public void Remove(Team team) => _items.Remove(team);
}

internal class InMemoryInvitationRepository : IInvitationRepository
{
    private readonly List<Invitation> _items;
    public InMemoryInvitationRepository(List<Invitation> items) => _items = items;

    public Task<Invitation?> GetByTokenAsync(string token) => Task.FromResult(_items.FirstOrDefault(i => i.Token == token));
    public Task<Invitation?> FindPendingAsync(int workspaceId, string email) =>
        Task.FromResult(_items.FirstOrDefault(i => i.WorkspaceId == workspaceId && i.Status == InvitationStatus.Pending
                                                    && string.Equals(i.Email, email, StringComparison.OrdinalIgnoreCase)));
    public Task<List<Invitation>> GetPendingAsync(int workspaceId) =>
        Task.FromResult(_items.Where(i => i.WorkspaceId == workspaceId && i.Status == InvitationStatus.Pending).ToList());
    public Task AddAsync(Invitation invitation) { _items.Add(invitation); return Task.CompletedTask; }
}

internal class InMemoryTaskRepository : ITaskRepository
{
    private readonly List<TaskItem> _items;
    private readonly List<Project> _projects;
    public InMemoryTaskRepository(List<TaskItem> items, List<Project> projects) { _items = items; _projects = projects; }

    public Task<TaskItem?> GetByIdAsync(int id) => Task.FromResult(_items.FirstOrDefault(t => t.Id == id));
    public Task<int?> GetWorkspaceIdAsync(int taskId)
    {
        var task = _items.FirstOrDefault(t => t.Id == taskId);
        var project = task == null ? null : _projects.FirstOrDefault(p => p.Id == task.ProjectId);
        return Task.FromResult<int?>(project?.WorkspaceId);
    }
    public Task<List<TaskItem>> GetByProjectAsync(int projectId) => Task.FromResult(_items.Where(t => t.ProjectId == projectId).ToList());
    public Task<List<TaskItem>> GetSubtasksAsync(int parentTaskId) => Task.FromResult(_items.Where(t => t.ParentTaskId == parentTaskId).ToList());
    public Task AddAsync(TaskItem task) { _items.Add(task); return Task.CompletedTask; }
}

internal class InMemoryCommentRepository : ICommentRepository
{
    private readonly List<Comment> _items;
    public InMemoryCommentRepository(List<Comment> items) => _items = items;

    public Task<Comment?> GetByIdAsync(int id) => Task.FromResult(_items.FirstOrDefault(c => c.Id == id));
    public Task<List<Comment>> GetByTaskAsync(int taskId) =>
        Task.FromResult(_items.Where(c => c.TaskItemId == taskId).OrderBy(c => c.CreatedAt).ThenBy(c => c.Id).ToList());
    public Task AddAsync(Comment comment) { _items.Add(comment); return Task.CompletedTask; }
    public void Remove(Comment comment) => _items.Remove(comment);
}

internal class InMemoryAttachmentRepository : IAttachmentRepository
{
    private readonly List<Attachment> _items;
    public InMemoryAttachmentRepository(List<Attachment> items) => _items = items;

    public Task<Attachment?> GetByIdAsync(int id) => Task.FromResult(_items.FirstOrDefault(a => a.Id == id));
    public Task<List<Attachment>> GetByTaskAsync(int taskId) =>
        Task.FromResult(_items.Where(a => a.TaskItemId == taskId).OrderBy(a => a.UploadedAt).ThenBy(a => a.Id).ToList());
    public Task AddAsync(Attachment attachment) { _items.Add(attachment); return Task.CompletedTask; }
    public void Remove(Attachment attachment) => _items.Remove(attachment);
}

internal class InMemoryTimeEntryRepository : ITimeEntryRepository
{
    private readonly List<TimeEntry> _items;
    private readonly List<TaskItem> _tasks;
    public InMemoryTimeEntryRepository(List<TimeEntry> items, List<TaskItem> tasks) { _items = items; _tasks = tasks; }

    public Task<TimeEntry?> GetByIdAsync(int id) => Task.FromResult(_items.FirstOrDefault(e => e.Id == id));
    public Task<TimeEntry?> GetRunningAsync(string userId) =>
        Task.FromResult(_items.FirstOrDefault(e => e.UserId == userId && e.EndedAt == null));
    public Task<List<TimeEntry>> GetByTaskAsync(int taskId) =>
        Task.FromResult(_items.Where(e => e.TaskItemId == taskId).OrderBy(e => e.StartedAt).ThenBy(e => e.Id).ToList());
    public Task<List<TimeEntry>> GetByProjectAsync(int projectId)
    {
        var ids = _tasks.Where(t => t.ProjectId == projectId).Select(t => t.Id).ToHashSet();
        return Task.FromResult(_items.Where(e => ids.Contains(e.TaskItemId)).ToList());
    }
    public Task<int> SumMinutesOnDateAsync(string userId, DateTime date) =>
        Task.FromResult(_items.Where(e => e.UserId == userId && e.EndedAt != null && e.StartedAt.Date == date.Date).Sum(e => e.Minutes));
    public Task AddAsync(TimeEntry entry) { _items.Add(entry); return Task.CompletedTask; }
    public void Remove(TimeEntry entry) => _items.Remove(entry);
}

internal class InMemoryNotificationRepository : INotificationRepository
{
    private readonly List<Notification> _items;
    public InMemoryNotificationRepository(List<Notification> items) => _items = items;

    public Task<List<Notification>> GetByUserAsync(string userId) => Task.FromResult(_items.Where(n => n.UserId == userId).ToList());
    public Task AddAsync(Notification notification) { _items.Add(notification); return Task.CompletedTask; }
}

/// <summary>Stand-in for the real file storage: the bytes stay in memory.</summary>
public class InMemoryFileStorage : IFileStorage
{
    private readonly Dictionary<string, byte[]> _files = new();
    public int Count => _files.Count;

    public async Task<string> SaveAsync(Stream content, string suggestedExtension)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer);
        var name = Guid.NewGuid().ToString("N") + suggestedExtension;
        _files[name] = buffer.ToArray();
        return name;
    }

    public Task<Stream> OpenReadAsync(string storedName) =>
        Task.FromResult<Stream>(new MemoryStream(_files[storedName]));

    public Task DeleteAsync(string storedName)
    {
        _files.Remove(storedName);
        return Task.CompletedTask;
    }

    public bool Exists(string storedName) => _files.ContainsKey(storedName);
}

/// <summary>Stand-in for member 1's Identity-based user lookup.</summary>
public class InMemoryUserDirectory : IUserDirectory
{
    private readonly List<UserInfo> _users = new();

    public InMemoryUserDirectory Add(string id, string fullName, string email, JobRole jobRole = JobRole.Employee)
    {
        _users.Add(new UserInfo(id, fullName, email, jobRole));
        return this;
    }

    public Task<UserInfo?> FindByEmailAsync(string email) =>
        Task.FromResult(_users.FirstOrDefault(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)));
    public Task<UserInfo?> FindByIdAsync(string id) => Task.FromResult(_users.FirstOrDefault(u => u.Id == id));
    public Task<List<UserInfo>> FindByJobRoleAsync(JobRole jobRole) => Task.FromResult(_users.Where(u => u.JobRole == jobRole).ToList());
}
