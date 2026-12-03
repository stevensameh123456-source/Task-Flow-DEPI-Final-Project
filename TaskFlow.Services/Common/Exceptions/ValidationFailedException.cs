namespace TaskFlow.Services.Common.Exceptions;

/// <summary>The input of a request is not valid (a FluentValidation validator rejected it). It is also a business-rule error.</summary>
public class ValidationFailedException : BusinessRuleException
{
    public ValidationFailedException(IReadOnlyList<string> errors) : base(string.Join(" ", errors)) => Errors = errors;

    public IReadOnlyList<string> Errors { get; }
}
