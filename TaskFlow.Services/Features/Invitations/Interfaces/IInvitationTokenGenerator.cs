namespace TaskFlow.Services.Features.Invitations.Interfaces;

public interface IInvitationTokenGenerator
{
    /// <summary>A new random secret for the link of an invitation.</summary>
    string Generate();
}
