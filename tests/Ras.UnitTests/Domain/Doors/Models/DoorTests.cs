using Ras.Domain.Doors.Models;
using Xunit;

namespace Ras.UnitTests.Domain.Doors.Models;

public class DoorTests
{
    private static readonly DateTimeOffset _createdAt = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Update_DeletedDoor_FailsWithDeletedAndKeepsNameAndLock()
    {
        var door = Door.Create(Guid.CreateVersion7(), "Main entrance", _createdAt, "lock-main-01");
        door.SoftDelete(_createdAt.AddDays(1));

        var result = door.Update("Lobby", "lock-lobby-01", _createdAt.AddDays(2));

        Assert.Equal(DoorErrors.Deleted, result.Error);
        Assert.Equal(("Main entrance", "lock-main-01"), (door.Name, door.LockId));
    }

    [Fact]
    public void Update_NullLock_KeepsTheCurrentLock()
    {
        var door = Door.Create(Guid.CreateVersion7(), "Main entrance", _createdAt, "lock-main-01");

        door.Update("Lobby", null, _createdAt.AddDays(1));

        Assert.Equal(("Lobby", "lock-main-01"), (door.Name, door.LockId));
    }

    [Fact]
    public void Delete_Twice_KeepsTheFirstDeletionTime()
    {
        var door = Door.Create(Guid.CreateVersion7(), "Main entrance", _createdAt);
        door.SoftDelete(_createdAt.AddDays(1));

        door.SoftDelete(_createdAt.AddDays(2));

        Assert.Equal(_createdAt.AddDays(1), door.DeletedAt);
    }
}
