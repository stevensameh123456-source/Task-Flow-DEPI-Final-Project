using FluentValidation;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Tasks.DTOs;

namespace TaskFlow.Services.Features.Tasks.Validators;

public class CreateTaskDtoValidator : BaseValidator<CreateTaskDto>
{
    public CreateTaskDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("Task title is required.")
            .Must(t => LengthBetween(t, 2, 150)).WithMessage("Task title must be between 2 and 150 characters.");
        RuleFor(x => x.TeamId).NotNull().GreaterThan(0).WithMessage("Choose the team responsible for this task.");
        RuleFor(x => x.Swimlane).MaximumLength(80).WithMessage("Swimlane name cannot exceed 80 characters.");
        RuleFor(x => x.Description).MaximumLength(2000).WithMessage("The description cannot be longer than 2000 characters.");
        RuleFor(x => x.EstimatedMinutes)
            .Must(v => v == null || (v >= 1 && v <= 100000)).WithMessage("The estimate must be between 1 and 100000 minutes.");
        RuleFor(x => x)
            .Must(x => x.StartDate == null || x.DueDate == null || x.DueDate.Value.Date >= x.StartDate.Value.Date)
            .WithMessage("The deadline cannot be before the start date.");
    }
}

public class UpdateTaskDtoValidator : BaseValidator<UpdateTaskDto>
{
    public UpdateTaskDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("Task title is required.")
            .Must(t => LengthBetween(t, 2, 150)).WithMessage("Task title must be between 2 and 150 characters.");
        RuleFor(x => x.TeamId).Must(v => v == null || v > 0).WithMessage("Choose a valid responsible team.");
        RuleFor(x => x.Swimlane).MaximumLength(80).WithMessage("Swimlane name cannot exceed 80 characters.");
        RuleFor(x => x.Description).MaximumLength(2000).WithMessage("The description cannot be longer than 2000 characters.");
        RuleFor(x => x.EstimatedMinutes)
            .Must(v => v == null || (v >= 1 && v <= 100000)).WithMessage("The estimate must be between 1 and 100000 minutes.");
    }
}
