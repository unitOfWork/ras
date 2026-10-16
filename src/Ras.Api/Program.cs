using Ras.Api.Middleware;
using Ras.Application;
using Ras.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemDetailsCustomization.AddTraceId);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddIdentityInfrastructure();

var app = builder.Build();

// First in the pipeline: unhandled exceptions and bare framework status codes (404, 405) both become ProblemDetails.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.Run();

// Ras.IntegrationTests uses WebApplicationFactory<Program>.
public partial class Program;
