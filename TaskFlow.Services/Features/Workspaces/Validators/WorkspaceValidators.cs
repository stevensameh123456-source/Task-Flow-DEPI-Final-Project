using FluentValidation;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Workspaces.DTOs;

namespace TaskFlow.Services.Features.Workspaces.Validators;

public class CreateWorkspaceDtoValidator : BaseValidator<CreateWorkspaceDto>
{
    public CreateWorkspaceDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Workspace name is required.")
            .Must(n => LengthBetween(n, 2, 100)).WithMessage("Workspace name must be between 2 and 100 characters.");
        RuleFor(x => x.Description).MaximumLength(500).WithMessage("The description cannot be longer than 500 characters.");
    }
}

public class UpdateWorkspaceDtoValidator : BaseValidator<UpdateWorkspaceDto>
{
    public UpdateWorkspaceDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Workspace name is required.")
            .Must(n => LengthBetween(n, 2, 100)).WithMessage("Workspace name must be between 2 and 100 characters.");
        RuleFor(x => x.Description).MaximumLength(500).WithMessage("The description cannot be longer than 500 characters.");
    }
}

public class AddWorkspaceMemberDtoValidator : BaseValidator<AddWorkspaceMemberDto>
{
    public AddWorkspaceMemberDtoValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage("Choose the person to add.");
        RuleFor(x => x.Role).IsInEnum().WithMessage("Unknown role.")
            .NotEqual(WorkspaceRole.Owner).WithMessage("Nobody can be added as Owner.");
    }
}

public class ChangeMemberRoleDtoValidator : BaseValidator<ChangeMemberRoleDto>
{
    public ChangeMemberRoleDtoValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage("Choose the person.");
        RuleFor(x => x.Role).IsInEnum().WithMessage("Unknown role.")
            .NotEqual(WorkspaceRole.Owner).WithMessage("A workspace has exactly one owner. The Owner role cannot be given.");
    }
}
