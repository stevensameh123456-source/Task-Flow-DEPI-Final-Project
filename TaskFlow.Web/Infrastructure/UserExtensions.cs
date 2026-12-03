using System.Security.Claims;

namespace TaskFlow.Web.Infrastructure;

public static class UserExtensions
{
    public static string UserId(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public static string FullName(this ClaimsPrincipal user)
    {
        var name = user.FindFirstValue("FullName");
        return string.IsNullOrWhiteSpace(name) ? (user.Identity?.Name ?? "User") : name;
    }

    public static string JobRoleName(this ClaimsPrincipal user)
    {
        var role = user.FindFirstValue("JobRole") ?? "Employee";
        return role switch
        {
            "TeamLeader" => "Team Leader",
            "ProjectManager" => "Project Manager",
            "SystemAdministrator" => "System Administrator",
            _ => role
        };
    }

    public static string AvatarUrl(string name, int size = 80, string background = "7567E8") =>
        $"https://ui-avatars.com/api/?name={Uri.EscapeDataString(name)}&background={background}&color=fff&size={size}";

    public static string Initials(string? name)
    {
        var parts = (name ?? "?").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "?";
        return parts.Length == 1 ? parts[0][..1].ToUpperInvariant() : (parts[0][..1] + parts[^1][..1]).ToUpperInvariant();
    }

    public static string Minutes(int minutes)
    {
        if (minutes <= 0) return "0m";
        var h = minutes / 60;
        var m = minutes % 60;
        return h == 0 ? $"{m}m" : m == 0 ? $"{h}h" : $"{h}h {m}m";
    }
}
