using FluentValidation;

namespace Ras.Application.Features.Doors.Commands.RenameDoor;

internal sealed class RenameDoorValidator : AbstractValidator<RenameDoorCommand>
{
    public RenameDoorValidator() => RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
}
