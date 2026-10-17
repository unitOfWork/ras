using Scalar.AspNetCore;

namespace Ras.Api.OpenApi;

/// <summary>
/// The OpenAPI document and its Scalar reference.
/// </summary>
internal static class OpenApiExtensions
{
    public static IServiceCollection AddOpenApiService(this IServiceCollection services) =>
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer<DocumentTransformer>();
            options.AddOperationTransformer<DocumentTransformer>();
        });

    public static void MapOpenApiReference(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapOpenApi().AllowAnonymous();
        endpoints.MapScalarApiReference().AllowAnonymous();
    }
}
