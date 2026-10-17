using Ras.Domain.Doors.Models;
using Xunit;

namespace Ras.UnitTests.Domain.Doors.Models;

public class DoorTests
{
    private static readonly DateTimeOffset _createdAt = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Rename_DeletedDoor_FailsWithDeletedAndKeepsName()
    {
        var door = Door.Create(Guid.CreateVersion7(), "Main entrance", _createdAt);
        door.Delete(_createdAt.AddDays(1));

        var result = door.Rename("Lobby", _createdAt.AddDays(2));

        Assert.Equal(DoorErrors.Deleted, result.Error);
        Assert.Equal("Main entrance", door.Name);
    }

    [Fact]
    public void Delete_Twice_KeepsTheFirstDeletionTime()
    {
        var door = Door.Create(Guid.CreateVersion7(), "Main entrance", _createdAt);
        door.Delete(_createdAt.AddDays(1));

        door.Delete(_createdAt.AddDays(2));

        Assert.Equal(_createdAt.AddDays(1), door.DeletedAt);
    }
}
