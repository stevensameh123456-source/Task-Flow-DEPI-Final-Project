using System.Security.Cryptography;
using TaskFlow.Services.Features.Invitations.Interfaces;

namespace TaskFlow.Services.Features.Invitations.Services;

public class InvitationTokenGenerator : IInvitationTokenGenerator
{
    public string Generate() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant(); // 48 random characters
}
