using FluentValidation;

namespace TaskFlow.Services.Common.Validation;

/// <summary>Base of every validator: the first failing rule of a property stops the others (so a null never reaches a later rule).</summary>
public abstract class BaseValidator<T> : AbstractValidator<T>
{
    protected BaseValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
    }

    /// <summary>The text, once trimmed, must have a length between min and max.</summary>
    protected static bool LengthBetween(string? value, int min, int max)
    {
        var length = value?.Trim().Length ?? 0;
        return length >= min && length <= max;
    }
}
