using FluentValidation;

namespace Ras.Application.Features.Doors.Commands.UpdateDoor;

internal sealed class UpdateDoorValidator : AbstractValidator<UpdateDoorCommand>
{
    public UpdateDoorValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.LockId).NotEmpty().MaximumLength(100).When(command => command.LockId is not null);
    }
}
