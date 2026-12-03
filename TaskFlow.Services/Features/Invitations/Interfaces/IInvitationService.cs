using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Invitations.DTOs;

namespace TaskFlow.Services.Features.Invitations.Interfaces;

public interface IInvitationService
{
    /// <summary>Creates an invitation (valid 7 days). The caller e-mails the link that contains the Token of the answer.</summary>
    Task<InvitationResponseDto> SendAsync(int workspaceId, string userId, SendInvitationDto dto);

    /// <summary>The invited person accepts. Returns the workspace id.</summary>
    Task<int> AcceptAsync(string userId, string userEmail, AcceptInvitationDto dto);

    Task RevokeAsync(int workspaceId, string userId, int invitationId);
    Task<List<InvitationResponseDto>> GetPendingAsync(int workspaceId, string userId);
}
