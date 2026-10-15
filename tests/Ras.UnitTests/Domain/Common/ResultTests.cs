using Ras.Domain.Common;
using Xunit;

namespace Ras.UnitTests.Domain.Common;

public class ResultTests
{
    [Fact]
    public void Failure_ErrorNone_Throws() =>
        Assert.Throws<ArgumentException>(() => Result.Failure(Error.None));

    [Fact]
    public void Success_NoArguments_HasErrorNone()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.Equal(Error.None, result.Error);
    }
}
