namespace TaskFlow.Services.Features.TimeTracking.Policies;

public static class TimeTrackingLimits
{
    public const int MaxTimerMinutes = 12 * 60;   // a forgotten timer counts at most 12 hours
    public const int MaxDayMinutes = 24 * 60;     // nobody works more than 24 hours in a day
    public const int MaxDaysBack = 30;
    public const double WarningPercent = 80;
}
