using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data.Entities;
using TaskFlow.Data.Identity;

namespace TaskFlow.Data.Context;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMember> WorkspaceMembers => Set<WorkspaceMember>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<Column> Columns => Set<Column>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<TaskItem> TaskItems => Set<TaskItem>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<TaskTemplate> TaskTemplates => Set<TaskTemplate>();
    public DbSet<SavedTaskFilter> SavedTaskFilters => Set<SavedTaskFilter>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<TaskLabel> TaskLabels => Set<TaskLabel>();
    public DbSet<TaskLabelLink> TaskLabelLinks => Set<TaskLabelLink>();
    public DbSet<TaskAssignee> TaskAssignees => Set<TaskAssignee>();
    public DbSet<TaskChecklistItem> TaskChecklistItems => Set<TaskChecklistItem>();
    public DbSet<TaskCustomField> TaskCustomFields => Set<TaskCustomField>();
    public DbSet<TaskCustomFieldValue> TaskCustomFieldValues => Set<TaskCustomFieldValue>();
    public DbSet<TaskDependency> TaskDependencies => Set<TaskDependency>();
    public DbSet<TaskPresence> TaskPresences => Set<TaskPresence>();
    public DbSet<ProjectMilestone> ProjectMilestones => Set<ProjectMilestone>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // the ASP.NET Identity tables
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        builder.Entity<ActivityLog>().HasIndex(x => new { x.WorkspaceId, x.CreatedAtUtc });
        builder.Entity<TaskTemplate>().HasIndex(x => new { x.WorkspaceId, x.Name });
        builder.Entity<SavedTaskFilter>().HasIndex(x => x.UserId);
        builder.Entity<SystemSetting>().HasIndex(x => x.Key).IsUnique();
        builder.Entity<TaskLabel>().HasIndex(x => new { x.WorkspaceId, x.Name }).IsUnique();
        builder.Entity<TaskLabelLink>().HasKey(x => new { x.TaskItemId, x.TaskLabelId });
        builder.Entity<TaskAssignee>().HasKey(x => new { x.TaskItemId, x.UserId });
        builder.Entity<TaskChecklistItem>().HasIndex(x => new { x.TaskItemId, x.Position });
        builder.Entity<TaskCustomField>().HasIndex(x => new { x.WorkspaceId, x.Name }).IsUnique();
        builder.Entity<TaskCustomFieldValue>().HasKey(x => new { x.TaskItemId, x.TaskCustomFieldId });
        builder.Entity<TaskDependency>().HasIndex(x => new { x.PredecessorTaskId, x.SuccessorTaskId }).IsUnique();
        builder.Entity<TaskPresence>().HasIndex(x => new { x.ProjectId, x.UserId }).IsUnique();
        builder.Entity<ProjectMilestone>().HasIndex(x => new { x.ProjectId, x.DueDate });
    }
}
