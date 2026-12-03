using TaskFlow.Data.Entities;

namespace TaskFlow.Data;

public record UserInfo(string Id, string FullName, string Email, JobRole JobRole = JobRole.Employee);

/// <summary>
/// Looks users up. Member 1 implements it on top of ASP.NET Identity (UserManager).
/// Member 2 needs it to know who an e-mail belongs to, the name of a person and his job role.
/// </summary>
public interface IUserDirectory
{
    Task<UserInfo?> FindByEmailAsync(string email);
    Task<UserInfo?> FindByIdAsync(string id);
    /// <summary>Everybody who has this job role (for example all team leaders to notify).</summary>
    Task<List<UserInfo>> FindByJobRoleAsync(JobRole jobRole);
}
