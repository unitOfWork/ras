using FluentValidation;

namespace Ras.Application.Features.Doors.Commands.CreateDoor;

internal sealed class CreateDoorValidator : AbstractValidator<CreateDoorCommand>
{
    public CreateDoorValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.LockId).NotEmpty().MaximumLength(100).When(command => command.LockId is not null);
    }
}
