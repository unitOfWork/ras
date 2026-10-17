using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Ras.Api.Endpoints;
using Ras.Application.Common.Exceptions;

namespace Ras.Api.Middleware;

/// <summary>
/// Last line of defence: any unhandled exception (including <c>DomainException</c>, which only a bug can cause) becomes a
/// 500 ProblemDetails. The exception message is shown in Development only, and the stack trace never.
/// A <see cref="ConflictException"/> (a race lost at save time) is the one exception: it becomes its 409.
/// </summary>
public sealed partial class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // The client went away: nobody is left to answer, and it isn't an error.
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            LogRequestAborted(httpContext.Request.Method, httpContext.Request.Path);
            return true;
        }

        // A race lost at save time is expected, not a bug: answered like a failed Result (same status, shape and code).
        if (exception is ConflictException conflict)
        {
            LogConflict(conflict.Error.Code, httpContext.Request.Method, httpContext.Request.Path);
            var problem = ((ProblemHttpResult)conflict.Error.ToProblem()).ProblemDetails;
            httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status409Conflict;
            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = problem });
        }

        LogUnhandledException(exception, httpContext.Request.Method, httpContext.Request.Path);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred.",
                Detail = environment.IsDevelopment() ? exception.Message : null,
            },
        });
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Request {Method} {Path} was aborted by the client.")]
    private partial void LogRequestAborted(string method, PathString path);

    [LoggerMessage(Level = LogLevel.Information, Message = "Request {Method} {Path} lost a race at save time: {Code}.")]
    private partial void LogConflict(string code, string method, PathString path);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception for {Method} {Path}.")]
    private partial void LogUnhandledException(Exception exception, string method, PathString path);
}
