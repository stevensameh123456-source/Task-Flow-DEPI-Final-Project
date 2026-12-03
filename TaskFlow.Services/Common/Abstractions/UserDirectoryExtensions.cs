using TaskFlow.Data;

namespace TaskFlow.Services.Common.Abstractions;

public static class UserDirectoryExtensions
{
    /// <summary>id -> full name for a set of users (an unknown id keeps the id as its name).</summary>
    public static async Task<Dictionary<string, string>> NamesAsync(this IUserDirectory users, IEnumerable<string> ids)
    {
        var names = new Dictionary<string, string>();
        foreach (var id in ids.Distinct())
            names[id] = (await users.FindByIdAsync(id))?.FullName ?? id;
        return names;
    }
}
