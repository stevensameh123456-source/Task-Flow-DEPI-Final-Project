using Microsoft.AspNetCore.Identity;
using TaskFlow.Data.Entities;

namespace TaskFlow.Data.Identity;

/// <summary>
/// The login account. Its Id (string) is the "UserId" that every entity of the business model stores
/// (Workspace.OwnerId, WorkspaceMember.UserId, TaskItem.AssigneeId ...).
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public JobRole JobRole { get; set; } = JobRole.Employee;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
