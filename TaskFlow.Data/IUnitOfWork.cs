using TaskFlow.Data.Repositories;

namespace TaskFlow.Data;

/// <summary>
/// THE CONTRACT with member 1. Member 1 implements it with Entity Framework + SQL Server.
/// Member 2 (business logic) only ever talks to this interface.
/// </summary>
public interface IUnitOfWork
{
    IWorkspaceRepository Workspaces { get; }
    IProjectRepository Projects { get; }
    ITeamRepository Teams { get; }
    IInvitationRepository Invitations { get; }
    ITaskRepository Tasks { get; }              // week 2
    ICommentRepository Comments { get; }        // week 2
    IAttachmentRepository Attachments { get; }  // week 2
    ITimeEntryRepository TimeEntries { get; }   // week 3
    INotificationRepository Notifications { get; } // week 4

    /// <summary>Saves every change made through the repositories in ONE transaction.</summary>
    Task<int> SaveChangesAsync();
}
