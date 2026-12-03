namespace TaskFlow.Services.Common.Exceptions;

/// <summary>The person is known but is not allowed to do this. (The web layer shows 403.)</summary>
public class UnauthorizedOperationException : Exception
{
    public UnauthorizedOperationException(string message) : base(message) { }
}
