using FluentValidation;

namespace CapsuleDemo.Api.Features.ProjectManagement.Validation;

public sealed class CreateProjectValidator : AbstractValidator<Application.CreateProjectCommand>
{
    public CreateProjectValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Project name is required.")
            .MaximumLength(100).WithMessage("Project name must not exceed 100 characters.");
    }
}
