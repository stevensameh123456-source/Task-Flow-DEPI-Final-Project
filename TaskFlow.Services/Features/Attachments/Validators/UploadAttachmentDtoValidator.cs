using FluentValidation;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Attachments.DTOs;
using TaskFlow.Services.Features.Attachments.Policies;

namespace TaskFlow.Services.Features.Attachments.Validators;

public class UploadAttachmentDtoValidator : BaseValidator<UploadAttachmentDto>
{
    public UploadAttachmentDtoValidator()
    {
        RuleFor(x => x.FileName).Must(n => AttachmentPolicy.CleanName(n).Length > 0).WithMessage("The file has no name.")
            .Must(n => AttachmentPolicy.IsAllowed(Path.GetExtension(AttachmentPolicy.CleanName(n))))
            .WithMessage($"This file type is not allowed. Allowed: {AttachmentPolicy.AllowedList}.");
        RuleFor(x => x.Size).GreaterThan(0).WithMessage("The file is empty.")
            .LessThanOrEqualTo(AttachmentPolicy.MaxSizeBytes).WithMessage($"The file is larger than {AttachmentPolicy.MaxSizeBytes / 1024 / 1024} MB.");
    }
}
