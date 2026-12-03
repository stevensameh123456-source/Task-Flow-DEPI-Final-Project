using FluentValidation;
using System.Text.RegularExpressions;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Projects.DTOs;

namespace TaskFlow.Services.Features.Projects.Validators;

public class CreateProjectDtoValidator : BaseValidator<CreateProjectDto>
{
    private static readonly Regex KeyRegex = new("^[A-Z][A-Z0-9]{1,9}$", RegexOptions.Compiled);

    public CreateProjectDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Project name is required.")
            .Must(n => LengthBetween(n, 2, 150)).WithMessage("Project name must be between 2 and 150 characters.");
        RuleFor(x => x.Key).NotEmpty().WithMessage("The project key is required.")
            .Must(k => KeyRegex.IsMatch(k.Trim().ToUpperInvariant()))
            .WithMessage("The project key must be 2 to 10 letters or digits and start with a letter (e.g. WEB).");
        RuleFor(x => x.Description).MaximumLength(1000).WithMessage("The description cannot be longer than 1000 characters.");
        RuleFor(x => x.Template).IsInEnum().WithMessage("Unknown template.");
    }
}

public class UpdateProjectDtoValidator : BaseValidator<UpdateProjectDto>
{
    public UpdateProjectDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Project name is required.")
            .Must(n => LengthBetween(n, 2, 150)).WithMessage("Project name must be between 2 and 150 characters.");
        RuleFor(x => x.Description).MaximumLength(1000).WithMessage("The description cannot be longer than 1000 characters.");
    }
}
