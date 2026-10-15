using System.Diagnostics;

namespace Ras.Api.Middleware;

/// <summary>
/// Applied to every ProblemDetails response, so clients can quote a trace id when reporting an error.
/// </summary>
public static class ProblemDetailsCustomization
{
    public static void AddTraceId(ProblemDetailsContext context) =>
        context.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
}
