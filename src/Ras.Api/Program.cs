using Ras.Api;
using Ras.Application;
using Ras.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApi()
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddIdentityInfrastructure();

var app = builder.Build();

app.UseApi();

app.Run();

// Ras.IntegrationTests uses WebApplicationFactory<Program>.
public partial class Program;
