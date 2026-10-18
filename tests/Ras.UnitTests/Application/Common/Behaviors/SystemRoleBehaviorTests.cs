using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Ras.Application;
using Ras.Application.Common.Behaviors;
using Ras.Application.Common.Models;
using Ras.Application.Common.Ports;
using Ras.Application.Common.Security;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;
using Xunit;

namespace Ras.UnitTests.Application.Common.Behaviors;

public class SystemRoleBehaviorTests
{
    private bool _handlerCalled;

    [Fact]
    public async Task Handle_EmployeeOnAdminRequest_Returns403AndSkipsHandler()
    {
        var behavior = new SystemRoleBehavior<AdminCommand, Result>(new EmployeeIdentity());

        var result = await behavior.Handle(new AdminCommand("Main entrance"), Handler, CancellationToken.None);

        Assert.False(_handlerCalled);
        Assert.Equal(AuthorizationErrors.SystemRoleRequiredCode, result.Error.Code);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Equal("This action requires the Admin role.", result.Error.Message);
    }

    [Fact]
    public async Task Handle_AdminOnAdminRequest_ReachesHandler()
    {
        var behavior = new SystemRoleBehavior<AdminCommand, Result>(new AdminIdentity());

        var result = await behavior.Handle(new AdminCommand("Main entrance"), Handler, CancellationToken.None);

        Assert.True(_handlerCalled);
        Assert.True(result.IsSuccess);
    }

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

    private Task<Result> Handler(CancellationToken ct)
    {
        _handlerCalled = true;
        return Task.FromResult(Result.Success());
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

    private class EmployeeIdentity : IIdentityProvider
    {
        public Guid UserId { get; } = Guid.CreateVersion7();
        public Guid TenantId { get; } = Guid.CreateVersion7();
        public virtual SystemRole SystemRole => SystemRole.Employee;
        public string Email => "someone@example.com";
    }

    private sealed class AdminIdentity : EmployeeIdentity
    {
        public override SystemRole SystemRole => SystemRole.Admin;
    }
}
