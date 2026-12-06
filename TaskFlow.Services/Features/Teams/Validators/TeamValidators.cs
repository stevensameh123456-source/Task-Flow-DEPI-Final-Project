using FluentValidation;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Teams.DTOs;

namespace TaskFlow.Services.Features.Teams.Validators;

public class CreateTeamDtoValidator : BaseValidator<CreateTeamDto>
{
    public CreateTeamDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Team name is required.")
            .Must(n => LengthBetween(n, 2, 80)).WithMessage("Team name must be between 2 and 80 characters.");
        RuleFor(x => x.Description).MaximumLength(300).WithMessage("The description cannot be longer than 300 characters.");
    }
}

public class AddTeamMemberDtoValidator : BaseValidator<AddTeamMemberDto>
{
    public AddTeamMemberDtoValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage("Choose the person to add.");
    }
}
