namespace TaskFlow.Services.Features.Notifications.DTOs;

public class NotificationResponseDto
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string Message { get; set; } = "";
    public string? Link { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
}
