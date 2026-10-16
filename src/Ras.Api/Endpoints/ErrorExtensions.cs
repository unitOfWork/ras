using Ras.Domain.Common;

namespace Ras.Api.Endpoints;

/// <summary>
/// Maps a domain <see cref="Error"/> to a ProblemDetails response; the one place where error types become HTTP status codes.
/// </summary>
public static class ErrorExtensions
{
    public static IResult ToProblem(this Error error)
    {
        if (error is ValidationError validation)
        {
            return Results.ValidationProblem(
                validation.Errors,
                detail: error.Message,
                extensions: new Dictionary<string, object?> { ["code"] = error.Code });
        }

        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
            // A new ErrorType must get an explicit status, not silently become a 500.
            _ => throw new ArgumentOutOfRangeException(nameof(error), error.Type, "Unmapped error type."),
        };

        return Results.Problem(
            detail: error.Message,
            statusCode: statusCode,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }
}
