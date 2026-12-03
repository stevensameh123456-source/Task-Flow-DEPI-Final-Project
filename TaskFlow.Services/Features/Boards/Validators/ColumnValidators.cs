using FluentValidation;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Boards.DTOs;

namespace TaskFlow.Services.Features.Boards.Validators;

public class CreateColumnDtoValidator : BaseValidator<CreateColumnDto>
{
    public CreateColumnDtoValidator()
    {
        RuleFor(x => x.WipLimit).GreaterThan(0).When(x => x.WipLimit != null).WithMessage("WIP limit must be greater than zero.");
        RuleFor(x => x.Name).NotEmpty().WithMessage("Column name is required.")
            .Must(n => LengthBetween(n, 1, 80)).WithMessage("Column name must be between 1 and 80 characters.");
    }
}

public class UpdateColumnDtoValidator : BaseValidator<UpdateColumnDto>
{
    public UpdateColumnDtoValidator()
    {
        RuleFor(x => x).Must(x => x.Name != null || x.Position != null || x.WipLimit != null || x.ClearWipLimit).WithMessage("Give a new name or a new position.");
        RuleFor(x => x.Name).Must(n => LengthBetween(n, 1, 80)).When(x => x.Name != null)
            .WithMessage("Column name must be between 1 and 80 characters.");
        RuleFor(x => x.WipLimit).GreaterThan(0).When(x => x.WipLimit != null).WithMessage("WIP limit must be greater than zero.");
        RuleFor(x => x.Position).GreaterThanOrEqualTo(0).When(x => x.Position != null)
            .WithMessage("The position cannot be negative.");
    }
}
