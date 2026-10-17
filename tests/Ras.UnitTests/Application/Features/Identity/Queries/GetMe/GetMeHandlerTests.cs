using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using Ras.Application;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Identity.Queries.GetMe;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;
using Xunit;

namespace Ras.UnitTests.Application.Features.Identity.Queries.GetMe;

public class GetMeHandlerTests
{
    private static readonly DateTimeOffset _fixedTime = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private static readonly IMapper _mapper =
        new MapperConfiguration(configuration => configuration.AddMaps(typeof(ApplicationServiceExtensions).Assembly), NullLoggerFactory.Instance).CreateMapper();

    private readonly User _user = User.Create(Guid.CreateVersion7(), "Jane", "Doe", SystemRole.Employee, _fixedTime);

    [Fact]
    public async Task Handle_UserFound_ReturnsProfileWithEmailFromIdentity()
    {
        var identity = new FakeIdentityProvider(_user.Id, _user.TenantId, "jane@example.com");

        var result = await new GetMeHandler(identity, new FakeUserRepository(_user), _mapper).Handle(new GetMeQuery(), CancellationToken.None);

        var me = result.Value;
        Assert.Equal(_user.Id, me.Id);
        Assert.Equal("jane@example.com", me.Email);
        Assert.Equal("Jane", me.FirstName);
        Assert.Equal("Doe", me.LastName);
        Assert.Equal(_user.TenantId, me.TenantId);
        Assert.Equal("Employee", me.SystemRole);
        Assert.Equal("Active", me.Status);
    }

    [Fact]
    public async Task Handle_UserNotFound_ReturnsNotFound()
    {
        var identity = new FakeIdentityProvider(_user.Id, _user.TenantId, "jane@example.com");

        var result = await new GetMeHandler(identity, new FakeUserRepository(null), _mapper).Handle(new GetMeQuery(), CancellationToken.None);

        Assert.Equal(UserErrors.NotFound, result.Error);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    private sealed class FakeIdentityProvider(Guid userId, Guid tenantId, string email) : IIdentityProvider
    {
        public Guid UserId => userId;
        public Guid TenantId => tenantId;
        public SystemRole SystemRole => SystemRole.Employee;
        public string Email => email;
    }

    private sealed class FakeUserRepository(User? user) : IUserRepository
    {
        public Task<User?> GetByCredentialsIdAsync(Guid credentialsId, CancellationToken ct) => throw new NotSupportedException();

        public Task<User?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct) =>
            Task.FromResult(user is not null && user.TenantId == tenantId && user.Id == id ? user : null);

        public void Add(User user) => throw new NotSupportedException();
    }
}
