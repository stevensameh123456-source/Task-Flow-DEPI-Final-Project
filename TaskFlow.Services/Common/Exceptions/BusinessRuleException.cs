namespace TaskFlow.Services.Common.Exceptions;

/// <summary>A business rule was broken (bad input, a limit, a duplicate...). The message is safe to show to the user.</summary>
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
}
