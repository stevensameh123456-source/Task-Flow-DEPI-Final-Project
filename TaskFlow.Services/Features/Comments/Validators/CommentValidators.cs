using FluentValidation;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Comments.DTOs;

namespace TaskFlow.Services.Features.Comments.Validators;

public class CreateCommentDtoValidator : BaseValidator<CreateCommentDto>
{
    public CreateCommentDtoValidator()
    {
        RuleFor(x => x.Text).NotEmpty().WithMessage("The comment is required.")
            .Must(t => LengthBetween(t, 1, 2000)).WithMessage("The comment must be between 1 and 2000 characters.");
    }
}

public class UpdateCommentDtoValidator : BaseValidator<UpdateCommentDto>
{
    public UpdateCommentDtoValidator()
    {
        RuleFor(x => x.Text).NotEmpty().WithMessage("The comment is required.")
            .Must(t => LengthBetween(t, 1, 2000)).WithMessage("The comment must be between 1 and 2000 characters.");
    }
}
