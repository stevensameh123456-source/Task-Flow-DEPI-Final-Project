using TaskFlow.Data.Entities;

namespace TaskFlow.Services.Features.Invitations.DTOs;

public class SendInvitationDto
{
    public string Email { get; set; } = "";
    public WorkspaceRole Role { get; set; } = WorkspaceRole.Member;
}
