namespace TaskFlow.Services.Common.Exceptions;

/// <summary>The thing was not found. (The web layer shows 404.)</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}
