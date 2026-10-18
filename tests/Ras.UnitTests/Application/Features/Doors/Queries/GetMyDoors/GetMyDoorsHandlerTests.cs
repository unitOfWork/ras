using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using Ras.Application;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Doors.Models;
using Ras.Application.Features.Doors.Queries.GetMyDoors;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Repositories;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;
using Xunit;

namespace Ras.UnitTests.Application.Features.Doors.Queries.GetMyDoors;

public class GetMyDoorsHandlerTests
{
    private static readonly DateTimeOffset _fixedTime = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private static readonly IMapper _mapper =
        new MapperConfiguration(configuration => configuration.AddMaps(typeof(ApplicationServiceExtensions).Assembly), NullLoggerFactory.Instance).CreateMapper();

    private readonly Guid _tenantId = Guid.CreateVersion7();
    private readonly User _user;

    public GetMyDoorsHandlerTests() => _user = User.Create(_tenantId, "Jane", "Doe", SystemRole.Employee, _fixedTime);

    [Fact]
    public async Task Handle_ActiveUser_ReturnsMappedDoors()
    {
        var withLock = Door.Create(_tenantId, "Main entrance", _fixedTime, "lock-main-01");
        var withoutLock = Door.Create(_tenantId, "Storage room", _fixedTime);
        var doors = new FakeDoorReadOnlyRepository([withLock, withoutLock]);

        var result = await Handle(doors);

        Assert.Equal([new MyDoorDto(withLock.Id, "Main entrance", true), new MyDoorDto(withoutLock.Id, "Storage room", false)], result.Value);
        Assert.Equal((_tenantId, _user.Id), Assert.Single(doors.Queries));
    }

    [Fact]
    public async Task Handle_DeactivatedUser_Returns403WithoutQueryingDoors()
    {
        _user.Deactivate(_fixedTime);
        var doors = new FakeDoorReadOnlyRepository([]);

        var result = await Handle(doors);

        Assert.Equal(UserErrors.Deactivated, result.Error);
        Assert.Empty(doors.Queries);
    }

    private Task<Result<IReadOnlyList<MyDoorDto>>> Handle(FakeDoorReadOnlyRepository doors)
    {
        var handler = new GetMyDoorsHandler(new FakeIdentityProvider(_user.Id, _tenantId), new FakeUserRepository(_user), doors, _mapper);
        return handler.Handle(new GetMyDoorsQuery(), CancellationToken.None);
    }

    private sealed class FakeIdentityProvider(Guid userId, Guid tenantId) : IIdentityProvider
    {
        public Guid UserId => userId;
        public Guid TenantId => tenantId;
        public SystemRole SystemRole => SystemRole.Employee;
        public string Email => "jane@example.com";
    }

    private sealed class FakeUserRepository(User user) : IUserRepository
    {
        public Task<User?> GetByCredentialsIdAsync(Guid credentialsId, CancellationToken ct) => throw new NotSupportedException();

        public Task<IReadOnlyList<UserDetails>> GetAllAsync(Guid tenantId, CancellationToken ct) => throw new NotSupportedException();

        public Task<User?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct) =>
            Task.FromResult(user.TenantId == tenantId && user.Id == id ? user : null);

        public void Add(User user) => throw new NotSupportedException();
    }

    // The grant filtering is SQL, covered by the integration tests: this fake returns its doors as they are.
    private sealed class FakeDoorReadOnlyRepository(IReadOnlyList<Door> doors) : IDoorReadOnlyRepository
    {
        public List<(Guid TenantId, Guid UserId)> Queries { get; } = [];

        public Task<IReadOnlyList<Door>> GetUserDoorsAsync(Guid tenantId, Guid userId, CancellationToken ct)
        {
            Queries.Add((tenantId, userId));
            return Task.FromResult(doors);
        }

        public Task<IReadOnlyList<Door>> GetAllAsync(Guid tenantId, CancellationToken ct) => throw new NotSupportedException();

        public Task<bool> NameExistsAsync(Guid tenantId, string name, Guid? excludeDoorId, CancellationToken ct) => throw new NotSupportedException();

        public Task<bool> LockIdExistsAsync(string lockId, Guid? excludeDoorId, CancellationToken ct) => throw new NotSupportedException();
    }
}
