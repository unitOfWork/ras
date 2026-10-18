using Ras.Application.Common.Behaviors;
using Xunit;

namespace Ras.UnitTests.Application.Common.Behaviors;

public class BehaviorExtensionsTests
{
    [Theory]
    [InlineData("Name", "name")]
    [InlineData("Address.Street", "address.street")]
    [InlineData("Items[0].Name", "items[0].name")]
    public void ToCamelCase_PropertyPath_CamelCasesEverySegment(string propertyName, string expected) =>
        Assert.Equal(expected, propertyName.ToCamelCase());
}
