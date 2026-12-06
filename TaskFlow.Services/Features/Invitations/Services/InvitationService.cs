using FluentValidation;
using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Invitations.DTOs;
using TaskFlow.Services.Features.Invitations.Interfaces;
using TaskFlow.Services.Features.Invitations.Mappers;
using TaskFlow.Services.Features.Permissions.Interfaces;
using TaskFlow.Services.Features.Permissions.Policies;
using TaskFlow.Services.Features.Workspaces.Policies;
using TaskFlow.Services.Features.Notifications.Interfaces;

namespace TaskFlow.Services.Features.Invitations.Services;

public class InvitationService : IInvitationService
{
    public const int ExpiryDays = 7;
    public const int MaxMembers = WorkspaceLimits.MaxMembers;

    private readonly IUnitOfWork _uow;
    private readonly IPermissionService _permissions;
    private readonly IUserDirectory _users;
    private readonly IClock _clock;
    private readonly IInvitationTokenGenerator _tokens;
    private readonly IAuditLogger _audit;
    private readonly INotificationService _notifications;
    private readonly IValidator<SendInvitationDto> _sendValidator;
    private readonly IValidator<AcceptInvitationDto> _acceptValidator;

    public InvitationService(IUnitOfWork uow, IPermissionService permissions, IUserDirectory users, IClock clock,
                             IInvitationTokenGenerator tokens, IAuditLogger audit, INotificationService notifications,
                             IValidator<SendInvitationDto> sendValidator, IValidator<AcceptInvitationDto> acceptValidator)
    {
        _uow = uow;
        _permissions = permissions;
        _users = users;
        _clock = clock;
        _tokens = tokens;
        _audit = audit;
        _notifications = notifications;
        _sendValidator = sendValidator;
        _acceptValidator = acceptValidator;
    }

    public async Task<InvitationResponseDto> SendAsync(int workspaceId, string userId, SendInvitationDto dto)
    {
        // 1) who is asking, and may he invite?
        var inviter = await _permissions.RequireAsync(workspaceId, userId, Permission.InviteMembers);

        // 2) is the input valid?
        await _sendValidator.EnsureValidAsync(dto);
        var email = dto.Email.Trim().ToLowerInvariant();
        if (!RolePermissionMatrix.CanAssign(inviter.Role, dto.Role))
            throw new UnauthorizedOperationException($"You can only invite people to roles below your own role ({inviter.Role}).");

        // 3) is the person already inside?
        var workspace = (await _uow.Workspaces.GetWithMembersAsync(workspaceId))!;
        var existing = await _users.FindByEmailAsync(email);
        if (existing != null && workspace.Members.Any(m => m.UserId == existing.Id))
            throw new BusinessRuleException("This person is already a member of the workspace.");

        // 4) is there already an open invitation?
        var now = _clock.UtcNow;
        var pending = await _uow.Invitations.FindPendingAsync(workspaceId, email);
        if (pending != null)
        {
            if (pending.ExpiresAt > now) throw new BusinessRuleException("This e-mail already has a pending invitation.");
            pending.Status = InvitationStatus.Expired; // the old one is dead: a new one may be sent
        }

        // 5) is there room? (members + people still invited)
        var openInvitations = (await _uow.Invitations.GetPendingAsync(workspaceId)).Count(i => i.ExpiresAt > now);
        if (workspace.Members.Count + openInvitations >= MaxMembers)
            throw new BusinessRuleException($"A workspace can have at most {MaxMembers} members.");

        var invitation = new Invitation
        {
            WorkspaceId = workspaceId, Email = email, Role = dto.Role, InvitedById = userId,
            Token = _tokens.Generate(), CreatedAt = now, ExpiresAt = now.AddDays(ExpiryDays)
        };
        await _uow.Invitations.AddAsync(invitation);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "MemberInvited", nameof(Invitation), invitation.Id, $"{email} as {dto.Role}", workspaceId);
        return InvitationMapper.ToDto(invitation, includeToken: true);
    }

    public async Task<int> AcceptAsync(string userId, string userEmail, AcceptInvitationDto dto)
    {
        await _acceptValidator.EnsureValidAsync(dto);
        var invitation = await _uow.Invitations.GetByTokenAsync(dto.Token)
                         ?? throw new NotFoundException("This invitation does not exist.");

        if (invitation.Status != InvitationStatus.Pending)
            throw new BusinessRuleException($"This invitation is {invitation.Status.ToString().ToLowerInvariant()}.");

        if (invitation.ExpiresAt <= _clock.UtcNow)
        {
            invitation.Status = InvitationStatus.Expired;
            await _uow.SaveChangesAsync();
            throw new BusinessRuleException("This invitation has expired. Ask for a new one.");
        }

        if (!string.Equals(invitation.Email, userEmail?.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedOperationException("This invitation was sent to another e-mail address.");

        var workspace = await _uow.Workspaces.GetWithMembersAsync(invitation.WorkspaceId)
                        ?? throw new NotFoundException("The workspace no longer exists.");

        if (workspace.Members.All(m => m.UserId != userId))
        {
            if (workspace.Members.Count >= MaxMembers)
                throw new BusinessRuleException($"The workspace is full ({MaxMembers} members).");
            workspace.Members.Add(new WorkspaceMember { WorkspaceId = workspace.Id, UserId = userId, Role = invitation.Role });
        }

        invitation.Status = InvitationStatus.Accepted;
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "InvitationAccepted", nameof(Invitation), invitation.Id, null, workspace.Id);
        if (invitation.InvitedById != userId)
        {
            var acceptedUser = await _users.FindByIdAsync(userId);
            var acceptedName = acceptedUser?.FullName ?? "A teammate";
            await _notifications.NotifyAsync(invitation.InvitedById,
                $"{acceptedName} accepted your invitation and joined the workspace.",
                $"/Workspaces/Details/{workspace.Id}?tab=members");
        }
        return workspace.Id;
    }

    public async Task RevokeAsync(int workspaceId, string userId, int invitationId)
    {
        await _permissions.RequireAsync(workspaceId, userId, Permission.InviteMembers);
        var invitation = (await _uow.Invitations.GetPendingAsync(workspaceId)).FirstOrDefault(i => i.Id == invitationId)
                         ?? throw new NotFoundException("Pending invitation not found.");
        invitation.Status = InvitationStatus.Revoked;
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "InvitationRevoked", nameof(Invitation), invitationId, invitation.Email, workspaceId);
    }

    public async Task<List<InvitationResponseDto>> GetPendingAsync(int workspaceId, string userId)
    {
        await _permissions.RequireAsync(workspaceId, userId, Permission.InviteMembers);
        var now = _clock.UtcNow;
        return (await _uow.Invitations.GetPendingAsync(workspaceId)).Where(i => i.ExpiresAt > now)
            .Select(i => InvitationMapper.ToDto(i)).ToList();
    }
}
