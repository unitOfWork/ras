using FluentValidation;

namespace Ras.Application.Features.Users.Commands.CreateUser;

// The password policy (length, character kinds) is Identity's: only "required" is checked here.
internal sealed class CreateUserValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserValidator()
    {
        RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(command => command.Password).NotEmpty();
        RuleFor(command => command.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(command => command.LastName).NotEmpty().MaximumLength(100);
        RuleFor(command => command.SystemRole).IsInEnum();
    }
}
