using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Ras.Api.Middleware;
using Ras.Domain.Common;
using Xunit;

namespace Ras.UnitTests.Api.Middleware;

public class ProblemDetailsMappingTests
{
    [Theory]
    [InlineData(ErrorType.Validation, 400)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    [InlineData(ErrorType.Unauthorized, 401)]
    [InlineData(ErrorType.Forbidden, 403)]
    [InlineData(ErrorType.Unavailable, 503)]
    public void ToProblem_ErrorType_MapsToStatusCodeAndDetail(ErrorType type, int expectedStatus)
    {
        var error = new Error("Test.Code", "Something went wrong.", type);

        var problem = Assert.IsType<ProblemHttpResult>(error.ToProblem());

        Assert.Equal(expectedStatus, problem.StatusCode);
        Assert.Equal("Something went wrong.", problem.ProblemDetails.Detail);
        Assert.Equal("Test.Code", problem.ProblemDetails.Extensions["code"]);
    }

    [Fact]
    public void ToProblem_ValidationError_Returns400WithFieldErrorsAndCode()
    {
        var error = new ValidationError(new Dictionary<string, string[]> { ["Name"] = ["'Name' must not be empty."] });

        var problem = Assert.IsType<ProblemHttpResult>(error.ToProblem());
        var details = Assert.IsType<HttpValidationProblemDetails>(problem.ProblemDetails);

        Assert.Equal(400, problem.StatusCode);
        Assert.Equal(["'Name' must not be empty."], details.Errors["Name"]);
        Assert.Equal("Validation.Failed", details.Extensions["code"]);
    }

    [Fact]
    public void ToProblem_UnknownErrorType_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Error("X", "Y", (ErrorType)99).ToProblem());
}
