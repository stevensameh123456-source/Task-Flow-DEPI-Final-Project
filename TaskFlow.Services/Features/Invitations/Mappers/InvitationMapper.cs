using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Invitations.DTOs;

namespace TaskFlow.Services.Features.Invitations.Mappers;

public static class InvitationMapper
{
    public static InvitationResponseDto ToDto(Invitation invitation, bool includeToken = false) => new()
    {
        Id = invitation.Id,
        WorkspaceId = invitation.WorkspaceId,
        Email = invitation.Email,
        Role = invitation.Role,
        Token = includeToken ? invitation.Token : null,
        InvitedById = invitation.InvitedById,
        CreatedAt = invitation.CreatedAt,
        ExpiresAt = invitation.ExpiresAt,
        Status = invitation.Status
    };
}
