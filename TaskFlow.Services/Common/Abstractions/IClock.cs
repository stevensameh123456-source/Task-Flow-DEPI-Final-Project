namespace TaskFlow.Services.Common.Abstractions;

/// <summary>The current time. A separate interface so tests can use a fake clock (to test "invitation expired").</summary>
public interface IClock
{
    DateTime UtcNow { get; }
}

public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
