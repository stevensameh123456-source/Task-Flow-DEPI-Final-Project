namespace TaskFlow.Services.Features.Attachments.Policies;

/// <summary>What may be uploaded. The server decides the content type from the extension: it never trusts the browser.</summary>
public static class AttachmentPolicy
{
    public const long MaxSizeBytes = 10 * 1024 * 1024; // 10 MB
    public const int MaxPerTask = 20;
    public const int MaxNameLength = 150;
    private const string InvalidChars = "<>:\"/\\|?*"; // forbidden in Windows file names (same result on every machine)

    private static readonly Dictionary<string, string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png", [".gif"] = "image/gif",
        [".pdf"] = "application/pdf",
        [".doc"] = "application/msword", [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xls"] = "application/vnd.ms-excel", [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".ppt"] = "application/vnd.ms-powerpoint", [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        [".txt"] = "text/plain", [".csv"] = "text/csv", [".zip"] = "application/zip"
    };

    public static bool IsAllowed(string extension) => Allowed.ContainsKey(extension);
    public static string ContentTypeFor(string extension) => Allowed[extension];
    public static string AllowedList => string.Join(", ", Allowed.Keys.OrderBy(k => k, StringComparer.Ordinal));

    /// <summary>"C:\fake\..\my report?.PDF" becomes "my report_.PDF": no folders, no forbidden characters, limited length.</summary>
    public static string CleanName(string? fileName)
    {
        var name = Path.GetFileName((fileName ?? string.Empty).Replace('\\', '/'));
        foreach (var c in name.Where(c => char.IsControl(c) || InvalidChars.Contains(c)).Distinct().ToList()) name = name.Replace(c, '_');
        name = name.Trim().Trim('.');
        if (name.Length > MaxNameLength)
        {
            var ext = Path.GetExtension(name);
            name = name[..(MaxNameLength - ext.Length)] + ext;
        }
        return name;
    }
}
