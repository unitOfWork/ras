using FluentValidation;

namespace Ras.Application.Features.Identity.Commands.Refresh;

internal sealed class RefreshValidator : AbstractValidator<RefreshCommand>
{
    public RefreshValidator()
    {
        RuleFor(command => command.RefreshToken).NotEmpty();
    }
}
