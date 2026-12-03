using FluentValidation;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.TimeTracking.DTOs;
using TaskFlow.Services.Features.TimeTracking.Policies;

namespace TaskFlow.Services.Features.TimeTracking.Validators;

public class StartTimeEntryDtoValidator : BaseValidator<StartTimeEntryDto>
{
    public StartTimeEntryDtoValidator()
    {
        RuleFor(x => x.TaskId).GreaterThan(0).WithMessage("Choose a task.");
    }
}

public class AddManualTimeEntryDtoValidator : BaseValidator<AddManualTimeEntryDto>
{
    public AddManualTimeEntryDtoValidator()
    {
        RuleFor(x => x.TaskId).GreaterThan(0).WithMessage("Choose a task.");
        RuleFor(x => x.Minutes).InclusiveBetween(1, TimeTrackingLimits.MaxDayMinutes).WithMessage("Time must be between 1 minute and 24 hours.");
        RuleFor(x => x.Note).MaximumLength(300).WithMessage("The note cannot be longer than 300 characters.");
    }
}
