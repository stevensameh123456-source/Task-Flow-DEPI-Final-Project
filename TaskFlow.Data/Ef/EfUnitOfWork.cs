using TaskFlow.Data.Context;
using TaskFlow.Data.Repositories;

namespace TaskFlow.Data.Ef;

/// <summary>The real IUnitOfWork: Entity Framework Core + SQL Server. One instance per web request.</summary>
public class EfUnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public EfUnitOfWork(AppDbContext db)
    {
        _db = db;
        Workspaces = new EfWorkspaceRepository(db);
        Projects = new EfProjectRepository(db);
        Teams = new EfTeamRepository(db);
        Invitations = new EfInvitationRepository(db);
        Tasks = new EfTaskRepository(db);
        Comments = new EfCommentRepository(db);
        Attachments = new EfAttachmentRepository(db);
        TimeEntries = new EfTimeEntryRepository(db);
        Notifications = new EfNotificationRepository(db);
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

    public Task<int> SaveChangesAsync() => _db.SaveChangesAsync();
}
