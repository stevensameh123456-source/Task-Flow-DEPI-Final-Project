using Microsoft.EntityFrameworkCore;
using TaskFlow.Data.Context;
using TaskFlow.Data.Entities;
using TaskFlow.Data.Identity;

namespace TaskFlow.Data.Ef;

/// <summary>Looks users up in the ASP.NET Identity table (AspNetUsers).</summary>
public class EfUserDirectory : IUserDirectory
{
    private readonly AppDbContext _db;
    public EfUserDirectory(AppDbContext db) => _db = db;

    public async Task<UserInfo?> FindByEmailAsync(string email)
    {
        var normalized = (email ?? string.Empty).Trim().ToUpperInvariant();
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.NormalizedEmail == normalized);
        return user == null ? null : ToInfo(user);
    }

    public async Task<UserInfo?> FindByIdAsync(string id)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        return user == null ? null : ToInfo(user);
    }

    public async Task<List<UserInfo>> FindByJobRoleAsync(JobRole jobRole)
    {
        var users = await _db.Users.AsNoTracking().Where(u => u.JobRole == jobRole).ToListAsync();
        return users.Select(ToInfo).ToList();
    }

    private static UserInfo ToInfo(ApplicationUser u) =>
        new(u.Id, string.IsNullOrWhiteSpace(u.FullName) ? (u.Email ?? u.UserName ?? u.Id) : u.FullName, u.Email ?? string.Empty, u.JobRole);
}
