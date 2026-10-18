using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Ras.Application;
using Ras.Application.Common.Behaviors;
using Ras.Application.Common.Ports;
using Ras.Application.Common.Security;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;
using Xunit;

namespace Ras.UnitTests.Application.Common.Behaviors;

public class SystemRoleBehaviorTests
{
    [Fact]
    public async Task Send_EmployeeWithInvalidAdminRequest_Returns403Not400()
    {
        // The real pipeline from AddApplication: proves authorization runs before validation.
        var services = new ServiceCollection()
            .AddLogging()
            .AddApplication()
            .AddSingleton<IIdentityProvider, EmployeeIdentity>()
            .AddSingleton<IValidator<AdminCommand>, AdminCommandValidator>()
            .AddTransient<IRequestHandler<AdminCommand, Result>, AdminCommandHandler>()
            .BuildServiceProvider();

        var result = await services.GetRequiredService<ISender>().Send(new AdminCommand(""), CancellationToken.None);

        Assert.Equal(AuthorizationErrors.SystemRoleRequiredCode, result.Error.Code);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
    }

    public sealed record AdminCommand(string Name) : IRequest<Result>, IRequiresSystemRole
    {
        SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
    }

    private sealed class AdminCommandValidator : AbstractValidator<AdminCommand>
    {
        public AdminCommandValidator() => RuleFor(command => command.Name).NotEmpty();
    }

    private sealed class AdminCommandHandler : IRequestHandler<AdminCommand, Result>
    {
        public Task<Result> Handle(AdminCommand request, CancellationToken ct) => Task.FromResult(Result.Success());
    }

    private sealed class EmployeeIdentity : IIdentityProvider
    {
        public Guid UserId { get; } = Guid.CreateVersion7();
        public Guid TenantId { get; } = Guid.CreateVersion7();
        public SystemRole SystemRole => SystemRole.Employee;
        public string Email => "someone@example.com";
    }
}
