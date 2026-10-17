using MediatR;
using Ras.Application.Features.AppRoles.Models;
using Ras.Application.Features.AppRoles.Queries.GetAppRoles;

namespace Ras.Api.Endpoints;

internal static class AppRoleEndpoints
{
    internal static void MapAppRoleEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/app-roles").WithTags("App roles");

        group.MapGet("/", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetAppRolesQuery(), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Ok(result.Value);
        })
        .WithName("GetAppRoles")
        .WithSummary("List the tenant's app roles")
        .WithDescription("Admin only (403 otherwise). The tenant's app roles ordered by name, each with the ids of the doors it grants.")
        .Produces<IReadOnlyList<AppRoleDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);
    }
}
