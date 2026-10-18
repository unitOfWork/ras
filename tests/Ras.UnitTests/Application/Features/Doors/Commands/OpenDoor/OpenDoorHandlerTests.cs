using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using Ras.Application;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Doors.Commands.OpenDoor;
using Ras.Application.Features.Doors.Models;
using Ras.Application.Features.Doors.Ports;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.AppRoles.Repositories;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Repositories;
using Ras.Domain.Events.Models;
using Ras.Domain.Events.Repositories;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;
using Xunit;

namespace Ras.UnitTests.Application.Features.Doors.Commands.OpenDoor;

public class OpenDoorHandlerTests
{
    private static readonly DateTimeOffset _fixedTime = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private static readonly IMapper _mapper =
        new MapperConfiguration(configuration => configuration.AddMaps(typeof(ApplicationServiceExtensions).Assembly), NullLoggerFactory.Instance).CreateMapper();

    private readonly Guid _tenantId = Guid.CreateVersion7();
    private readonly User _user;
    private readonly Door _door;
    private readonly AppRole _role;
    private readonly FakeAccessEventRepository _events = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    public OpenDoorHandlerTests()
    {
        _door = Door.Create(_tenantId, "Main entrance", _fixedTime, "lock-main-01");

        // A real grant chain: the user has the role and the role has the door, so the test breaks if roles stop loading.
        _role = AppRole.Create(_tenantId, "Staff", null, _fixedTime);
        _role.AttachDoor(_door);

        _user = User.Create(_tenantId, "Jane", "Doe", SystemRole.Employee, _fixedTime);
        _user.AttachRole(_role);
    }

    [Fact]
    public async Task Handle_AllowedAndLockOpens_ReturnsGrantedAndSavesGrantedEvent()
    {
        var gateway = new FakeLockGateway(Result.Success());

        var result = await Handle(_door.Id, gateway);

        Assert.Equal(new OpenDoorResponse(_door.Id, "Granted", _fixedTime), result.Value);
        Assert.Equal(EventOutcome.Granted, Assert.Single(_events.Added).Outcome);
        Assert.Equal(1, gateway.Calls);
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Handle_NoRoleGrantsTheDoor_Returns403AndSavesDeniedEvent()
    {
        _role.DetachDoor(_door.Id);
        var gateway = new FakeLockGateway(Result.Success());

        var result = await Handle(_door.Id, gateway);

        Assert.Equal(DoorErrors.AccessNotGranted, result.Error);
        Assert.Equal(EventOutcome.Denied, Assert.Single(_events.Added).Outcome);
        Assert.Equal(0, gateway.Calls);
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Handle_AllowedButLockUnreachable_Returns503AndSavesFailedEvent()
    {
        var gateway = new FakeLockGateway(Result.Failure(LockErrors.Unreachable));

        var result = await Handle(_door.Id, gateway);

        Assert.Equal(LockErrors.Unreachable, result.Error);
        Assert.Equal(EventOutcome.Failed, Assert.Single(_events.Added).Outcome);
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Handle_DeactivatedUser_Returns403WithoutEventOrLockCall()
    {
        _user.Deactivate(_fixedTime);
        var gateway = new FakeLockGateway(Result.Success());

        var result = await Handle(_door.Id, gateway);

        Assert.Equal(UserErrors.Deactivated, result.Error);
        AssertNothingRecorded();
        Assert.Equal(0, gateway.Calls);
    }

    [Fact]
    public async Task Handle_UnknownDoor_Returns404WithoutEvent()
    {
        var result = await Handle(Guid.CreateVersion7(), new FakeLockGateway(Result.Success()));

        Assert.Equal(DoorErrors.NotFound, result.Error);
        AssertNothingRecorded();
    }

    [Fact]
    public async Task Handle_DoorOfAnotherTenant_Returns404WithoutEvent()
    {
        var otherTenantDoor = Door.Create(Guid.CreateVersion7(), "Their entrance", _fixedTime, "lock-theirs-01");

        var result = await Handle(otherTenantDoor.Id, new FakeLockGateway(Result.Success()), otherTenantDoor);

        Assert.Equal(DoorErrors.NotFound, result.Error);
        AssertNothingRecorded();
    }

    [Fact]
    public async Task Handle_DoorWithoutLock_Returns409WithoutEvent()
    {
        var doorWithoutLock = Door.Create(_tenantId, "Storage room", _fixedTime);
        _role.AttachDoor(doorWithoutLock);

        var result = await Handle(doorWithoutLock.Id, new FakeLockGateway(Result.Success()), doorWithoutLock);

        Assert.Equal(DoorErrors.NoLockInstalled, result.Error);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        AssertNothingRecorded();
    }

    private Task<Result<OpenDoorResponse>> Handle(Guid doorId, FakeLockGateway gateway, params Door[] extraDoors)
    {
        var handler = new OpenDoorHandler(
            new FakeIdentityProvider(_user.Id, _tenantId),
            new FakeUserRepository(_user),
            new FakeDoorRepository([_door, .. extraDoors]),
            new FakeAppRoleRepository([_role]),
            _events,
            gateway,
            _unitOfWork,
            new FixedTimeProvider(_fixedTime),
            _mapper);

        return handler.Handle(new OpenDoorCommand(doorId), CancellationToken.None);
    }

    private void AssertNothingRecorded()
    {
        Assert.Empty(_events.Added);
        Assert.Equal(0, _unitOfWork.Saves);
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

    // Tenant-scoped like the real repositories.
    private sealed class FakeDoorRepository(IReadOnlyList<Door> doors) : IDoorRepository
    {
        public Task<Door?> GetByIdAsync(Guid tenantId, Guid doorId, CancellationToken ct) =>
            Task.FromResult(doors.SingleOrDefault(door => door.TenantId == tenantId && door.Id == doorId));

        public Task<IReadOnlyList<Door>> GetUserDoorsAsync(Guid tenantId, Guid userId, CancellationToken ct) => throw new NotSupportedException();

        public Task<IReadOnlyList<Door>> GetAllAsync(Guid tenantId, CancellationToken ct) => throw new NotSupportedException();

        public Task<bool> NameExistsAsync(Guid tenantId, string name, Guid? excludeDoorId, CancellationToken ct) => throw new NotSupportedException();

        public Task<bool> LockIdExistsAsync(string lockId, Guid? excludeDoorId, CancellationToken ct) => throw new NotSupportedException();

        public Task<IReadOnlyList<Door>> GetByIdsAsync(Guid tenantId, IReadOnlyCollection<Guid> ids, CancellationToken ct) => throw new NotSupportedException();

        public void Add(Door door) => throw new NotSupportedException();
    }

    private sealed class FakeAppRoleRepository(IReadOnlyList<AppRole> roles) : IAppRoleRepository
    {
        public Task<IReadOnlyList<AppRole>> GetByIdsAsync(Guid tenantId, IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AppRole>>([.. roles.Where(role => role.TenantId == tenantId && ids.Contains(role.Id))]);

        public Task<IReadOnlyList<AppRole>> GetAllAsync(Guid tenantId, CancellationToken ct) => throw new NotSupportedException();

        public Task<bool> NameExistsAsync(Guid tenantId, string name, CancellationToken ct) => throw new NotSupportedException();

        public Task<AppRole?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct) => throw new NotSupportedException();

        public void Add(AppRole role) => throw new NotSupportedException();
    }

    private sealed class FakeAccessEventRepository : IAccessEventRepository
    {
        public List<AccessEvent> Added { get; } = [];

        public void Add(AccessEvent accessEvent) => Added.Add(accessEvent);

        public Task<IReadOnlyList<AccessEventDetails>> GetEventHistoryPageAsync(
            Guid tenantId, EventHistoryFilter filter, (DateTimeOffset OccurredAt, Guid Id)? after, int limit, CancellationToken ct) =>
            throw new NotSupportedException();
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int Saves { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            Saves++;
            return Task.FromResult(1);
        }
    }

    private sealed class FakeLockGateway(Result result) : ILockGateway
    {
        public int Calls { get; private set; }

        public Task<Result> OpenAsync(string lockId, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(result);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
