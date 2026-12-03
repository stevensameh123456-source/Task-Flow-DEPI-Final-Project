using FluentValidation;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.TaskWorkflow.DTOs;
using TaskFlow.Services.Features.Tasks.DTOs;

namespace TaskFlow.Services.Features.TaskWorkflow.Validators;

public class ChangeStatusDtoValidator : BaseValidator<ChangeStatusDto>
{
    public ChangeStatusDtoValidator()
    {
        RuleFor(x => x.NewStatus).IsInEnum().WithMessage("Unknown status.");
    }
}

public class AssignTaskDtoValidator : BaseValidator<AssignTaskDto>
{
    public AssignTaskDtoValidator()
    {
        RuleFor(x => x.AssigneeId).NotEmpty().WithMessage("Choose the person who gets the task.");
    }
}
