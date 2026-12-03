namespace TaskFlow.Services.Common.Validation;

public static class TextHelper
{
    /// <summary>Trims the text. Empty becomes null.</summary>
    public static string? CleanOrNull(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }
}
