namespace TaskFlow.Data.Entities;

public class Invitation
{
    public int Id { get; set; }
    public int WorkspaceId { get; set; }
    public string Email { get; set; } = string.Empty;
    public WorkspaceRole Role { get; set; }
    /// <summary>Random secret inside the link that is e-mailed to the invited person.</summary>
    public string Token { get; set; } = string.Empty;
    public string InvitedById { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;
}
