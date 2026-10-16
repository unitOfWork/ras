using Ras.Domain.Common;
using Xunit;

namespace Ras.UnitTests.Domain.Common;

public class ResultTests
{
    [Fact]
    public void Failure_ErrorNone_Throws() =>
        Assert.Throws<ArgumentException>(() => Result.Failure(Error.None));
}
