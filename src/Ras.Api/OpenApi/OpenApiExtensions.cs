using Scalar.AspNetCore;

namespace Ras.Api.OpenApi;

/// <summary>
/// The OpenAPI document and its Scalar reference.
/// </summary>
internal static class OpenApiExtensions
{
    public static IServiceCollection AddRasOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer<DocumentTransformer>();
            options.AddOperationTransformer<DocumentTransformer>();
        });

    // Anonymous: the fallback policy would otherwise require a token to read the docs.
    public static void MapRasApiReference(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapOpenApi().AllowAnonymous();
        endpoints.MapScalarApiReference().AllowAnonymous();
    }
}
