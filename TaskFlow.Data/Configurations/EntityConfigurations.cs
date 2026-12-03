
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Data.Entities;
using TaskFlow.Data.Identity;

namespace TaskFlow.Data.Configurations;

// NOTE about user ids: the business entities keep the user id as a plain string (the Id of AspNetUsers).
// There is deliberately no foreign key to AspNetUsers, so that the business model does not depend on Identity.
// Delete behaviours are chosen so that SQL Server never sees "multiple cascade paths".

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> b)
    {
        b.Property(x => x.FullName).IsRequired().HasMaxLength(100);
    }
}

public class WorkspaceConfiguration : IEntityTypeConfiguration<Workspace>
{
    public void Configure(EntityTypeBuilder<Workspace> b)
    {
        b.ToTable("Workspaces");
        b.Property(x => x.Name).IsRequired().HasMaxLength(150);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.OwnerId).IsRequired().HasMaxLength(450);
        b.HasIndex(x => x.OwnerId);
        b.HasMany(x => x.Members).WithOne().HasForeignKey(m => m.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class WorkspaceMemberConfiguration : IEntityTypeConfiguration<WorkspaceMember>
{
    public void Configure(EntityTypeBuilder<WorkspaceMember> b)
    {
        b.ToTable("WorkspaceMembers");
        b.Property(x => x.UserId).IsRequired().HasMaxLength(450);
        b.HasIndex(x => new { x.WorkspaceId, x.UserId }).IsUnique();
        b.HasIndex(x => x.UserId);
    }
}

public class InvitationConfiguration : IEntityTypeConfiguration<Invitation>
{
    public void Configure(EntityTypeBuilder<Invitation> b)
    {
        b.ToTable("Invitations");
        b.Property(x => x.Email).IsRequired().HasMaxLength(256);
        b.Property(x => x.Token).IsRequired().HasMaxLength(100);
        b.Property(x => x.InvitedById).IsRequired().HasMaxLength(450);
        b.HasIndex(x => x.Token).IsUnique();
        b.HasIndex(x => new { x.WorkspaceId, x.Email });
        b.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> b)
    {
        b.ToTable("Projects");
        b.Property(x => x.Name).IsRequired().HasMaxLength(150);
        b.Property(x => x.Key).IsRequired().HasMaxLength(10);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.CreatedById).IsRequired().HasMaxLength(450);
        b.HasIndex(x => new { x.WorkspaceId, x.Key }).IsUnique();
        b.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Boards).WithOne().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class BoardConfiguration : IEntityTypeConfiguration<Board>
{
    public void Configure(EntityTypeBuilder<Board> b)
    {
        b.ToTable("Boards");
        b.Property(x => x.Name).IsRequired().HasMaxLength(150);
        b.HasMany(x => x.Columns).WithOne().HasForeignKey(x => x.BoardId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ColumnConfiguration : IEntityTypeConfiguration<Column>
{
    public void Configure(EntityTypeBuilder<Column> b)
    {
        b.ToTable("BoardColumns");
        b.Property(x => x.Name).IsRequired().HasMaxLength(100);
        b.ToTable(t => t.HasCheckConstraint("CK_BoardColumns_WipLimit", "[WipLimit] IS NULL OR [WipLimit] > 0"));
    }
}

public class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> b)
    {
        b.ToTable("Teams");
        b.Property(x => x.Name).IsRequired().HasMaxLength(100);
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasIndex(x => new { x.WorkspaceId, x.Name }).IsUnique();
        b.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Members).WithOne().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> b)
    {
        b.ToTable("TeamMembers");
        b.Property(x => x.UserId).IsRequired().HasMaxLength(450);
        b.HasIndex(x => new { x.TeamId, x.UserId }).IsUnique();
    }
}

public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> b)
    {
        b.ToTable("Tasks");
        b.Property(x => x.Title).IsRequired().HasMaxLength(150);
        b.Property(x => x.Swimlane).HasMaxLength(80);
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.AssigneeId).HasMaxLength(450);
        b.Property(x => x.CreatedById).IsRequired().HasMaxLength(450);
        b.Property(x => x.ReviewApprovedById).HasMaxLength(450);
        b.Property(x => x.ApprovalFeedback).HasMaxLength(1000);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => x.ProjectId);
        b.HasIndex(x => x.TeamId);
        b.HasIndex(x => x.AssigneeId);
        b.HasIndex(x => x.ParentTaskId);
        b.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Team>().WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Restrict);
        // A subtask points at its parent.
        b.HasOne<TaskItem>().WithMany().HasForeignKey(x => x.ParentTaskId).OnDelete(DeleteBehavior.Restrict);
        // ColumnId has no foreign key on purpose.
    }
}

public class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> b)
    {
        b.ToTable("Comments");
        b.Property(x => x.AuthorId).IsRequired().HasMaxLength(450);
        b.Property(x => x.Text).IsRequired().HasMaxLength(2000);
        b.HasIndex(x => x.TaskItemId);
        b.HasOne<TaskItem>().WithMany().HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> b)
    {
        b.ToTable("Attachments");
        b.Property(x => x.UploadedById).IsRequired().HasMaxLength(450);
        b.Property(x => x.FileName).IsRequired().HasMaxLength(260);
        b.Property(x => x.StoredName).IsRequired().HasMaxLength(100);
        b.Property(x => x.ContentType).IsRequired().HasMaxLength(150);
        b.HasIndex(x => x.TaskItemId);
        b.HasOne<TaskItem>().WithMany().HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class TimeEntryConfiguration : IEntityTypeConfiguration<TimeEntry>
{
    public void Configure(EntityTypeBuilder<TimeEntry> b)
    {
        b.ToTable("TimeEntries");
        b.Property(x => x.UserId).IsRequired().HasMaxLength(450);
        b.Property(x => x.Note).HasMaxLength(500);
        b.HasIndex(x => x.TaskItemId);
        b.HasIndex(x => new { x.UserId, x.EndedAt });
        b.HasOne<TaskItem>().WithMany().HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.ToTable("Notifications");
        b.Property(x => x.UserId).IsRequired().HasMaxLength(450);
        b.Property(x => x.Message).IsRequired().HasMaxLength(500);
        b.Property(x => x.Link).HasMaxLength(300);
        b.HasIndex(x => x.UserId);
    }
}

public class TaskEnhancementsConfiguration : IEntityTypeConfiguration<TaskLabel>
{
    public void Configure(EntityTypeBuilder<TaskLabel> b)
    {
        b.ToTable("TaskLabels");
        b.Property(x => x.Name).IsRequired().HasMaxLength(60);
        b.Property(x => x.Color).IsRequired().HasMaxLength(7);
        b.Property(x => x.CreatedById).HasMaxLength(450).IsRequired();
        b.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class TaskLabelLinkConfiguration : IEntityTypeConfiguration<TaskLabelLink>
{
    public void Configure(EntityTypeBuilder<TaskLabelLink> b)
    {
        b.ToTable("TaskLabelLinks");
        b.HasKey(x => new { x.TaskItemId, x.TaskLabelId });

        b.HasOne<TaskItem>()
            .WithMany()
            .HasForeignKey(x => x.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne<TaskLabel>()
            .WithMany()
            .HasForeignKey(x => x.TaskLabelId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public class TaskAssigneeConfiguration : IEntityTypeConfiguration<TaskAssignee>
{
    public void Configure(EntityTypeBuilder<TaskAssignee> b)
    {
        b.ToTable("TaskAssignees");
        b.HasKey(x => new { x.TaskItemId, x.UserId });
        b.Property(x => x.UserId).HasMaxLength(450);
        b.HasOne<TaskItem>().WithMany().HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class TaskChecklistItemConfiguration : IEntityTypeConfiguration<TaskChecklistItem>
{
    public void Configure(EntityTypeBuilder<TaskChecklistItem> b)
    {
        b.ToTable("TaskChecklistItems");
        b.Property(x => x.Text).IsRequired().HasMaxLength(300);
        b.Property(x => x.CreatedById).HasMaxLength(450);
        b.HasOne<TaskItem>().WithMany().HasForeignKey(x => x.TaskItemId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class TaskCustomFieldConfiguration : IEntityTypeConfiguration<TaskCustomField>
{
    public void Configure(EntityTypeBuilder<TaskCustomField> b)
    {
        b.ToTable("TaskCustomFields");
        b.Property(x => x.Name).IsRequired().HasMaxLength(80);
        b.Property(x => x.FieldType).IsRequired().HasMaxLength(20);
        b.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class TaskCustomFieldValueConfiguration : IEntityTypeConfiguration<TaskCustomFieldValue>
{
    public void Configure(EntityTypeBuilder<TaskCustomFieldValue> b)
    {
        b.ToTable("TaskCustomFieldValues");
        b.HasKey(x => new { x.TaskItemId, x.TaskCustomFieldId });
        b.Property(x => x.Value).HasMaxLength(2000);

        b.HasOne<TaskItem>()
            .WithMany()
            .HasForeignKey(x => x.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne<TaskCustomField>()
            .WithMany()
            .HasForeignKey(x => x.TaskCustomFieldId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public class TaskDependencyConfiguration : IEntityTypeConfiguration<TaskDependency>
{
    public void Configure(EntityTypeBuilder<TaskDependency> b)
    {
        b.ToTable("TaskDependencies");
        b.HasOne<TaskItem>().WithMany().HasForeignKey(x => x.PredecessorTaskId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<TaskItem>().WithMany().HasForeignKey(x => x.SuccessorTaskId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class TaskPresenceConfiguration : IEntityTypeConfiguration<TaskPresence>
{
    public void Configure(EntityTypeBuilder<TaskPresence> b)
    {
        b.ToTable("TaskPresences");
        b.Property(x => x.UserId).HasMaxLength(450).IsRequired();
        b.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProjectMilestoneConfiguration : IEntityTypeConfiguration<ProjectMilestone>
{
    public void Configure(EntityTypeBuilder<ProjectMilestone> b)
    {
        b.ToTable("ProjectMilestones");
        b.Property(x => x.Name).IsRequired().HasMaxLength(150);
        b.Property(x => x.Description).HasMaxLength(1000);
        b.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
    }
}
