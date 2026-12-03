namespace TaskFlow.Services.Features.TimeTracking.DTOs;

public enum TimeStatus
{
    NoEstimate = 0,
    OnTrack = 1,   // used less than 80% of the estimate
    Warning = 2,   // between 80% and 100%
    Over = 3       // more than the estimate
}
