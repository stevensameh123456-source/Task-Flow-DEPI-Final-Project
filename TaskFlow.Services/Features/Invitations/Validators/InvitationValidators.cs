using FluentValidation;
using System.Text.RegularExpressions;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Invitations.DTOs;

namespace TaskFlow.Services.Features.Invitations.Validators;

public class SendInvitationDtoValidator : BaseValidator<SendInvitationDto>
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public SendInvitationDtoValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("Enter a valid e-mail address.")
            .Must(e => EmailRegex.IsMatch(e.Trim())).WithMessage("Enter a valid e-mail address.");
        RuleFor(x => x.Role).IsInEnum().WithMessage("Unknown role.")
            .NotEqual(WorkspaceRole.Owner).WithMessage("Nobody can be invited as Owner.");
    }
}

public class AcceptInvitationDtoValidator : BaseValidator<AcceptInvitationDto>
{
    public AcceptInvitationDtoValidator()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("The invitation link is not valid.");
    }
}
