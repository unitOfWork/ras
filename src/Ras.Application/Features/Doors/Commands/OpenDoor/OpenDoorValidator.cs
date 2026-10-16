using FluentValidation;

namespace Ras.Application.Features.Doors.Commands.OpenDoor;

internal sealed class OpenDoorValidator : AbstractValidator<OpenDoorCommand>
{
    public OpenDoorValidator() => RuleFor(command => command.DoorId).NotEmpty();
}
