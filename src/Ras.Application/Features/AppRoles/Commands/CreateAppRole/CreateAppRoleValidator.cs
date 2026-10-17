using FluentValidation;

namespace Ras.Application.Features.AppRoles.Commands.CreateAppRole;

internal sealed class CreateAppRoleValidator : AbstractValidator<CreateAppRoleCommand>
{
    public CreateAppRoleValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Description).MaximumLength(500);
        RuleFor(command => command.DoorIds)
            .NotNull()
            .Must(doorIds => doorIds.Distinct().Count() == doorIds.Count).WithMessage("Door ids must not repeat.")
            .When(command => command.DoorIds is not null);
    }
}
