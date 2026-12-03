using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Invitations.DTOs;

/// <summary>An invitation. The Token is filled ONLY in the answer of "send": the caller e-mails it inside the link.</summary>
public class InvitationResponseDto
{
    public int Id { get; set; }
    public int WorkspaceId { get; set; }
    public string Email { get; set; } = "";
    public WorkspaceRole Role { get; set; }
    public string? Token { get; set; }
    public string InvitedById { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public InvitationStatus Status { get; set; }
}
