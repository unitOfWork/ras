using FluentValidation;

namespace Ras.Application.Features.Doors.Commands.AssignLock;

internal sealed class AssignLockValidator : AbstractValidator<AssignLockCommand>
{
    public AssignLockValidator() => RuleFor(command => command.LockId).NotEmpty().MaximumLength(100);
}
