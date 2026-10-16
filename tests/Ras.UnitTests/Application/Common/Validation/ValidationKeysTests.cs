using Ras.Application.Common.Validation;
using Xunit;

namespace Ras.UnitTests.Application.Common.Validation;

public class ValidationKeysTests
{
    [Theory]
    [InlineData("Name", "name")]
    [InlineData("Address.Street", "address.street")]
    [InlineData("Items[0].Name", "items[0].name")]
    public void ToCamelCase_PropertyPath_CamelCasesEverySegment(string propertyName, string expected) =>
        Assert.Equal(expected, ValidationKeys.ToCamelCase(propertyName));
}
