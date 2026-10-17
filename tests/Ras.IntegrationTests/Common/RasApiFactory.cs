using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ras.Api.Models;
using Ras.Infrastructure.Persistence;
using Ras.IntegrationTests.Common;
using Testcontainers.PostgreSql;
using Xunit;

[assembly: AssemblyFixture(typeof(RasApiFactory))]

namespace Ras.IntegrationTests.Common;

/// <summary>
/// The API against one real PostgreSQL for the whole test run, migrated and seeded with the demo data once.
/// Tests share that data, so each one uses its own users/doors or checks rows by id.
/// </summary>
public sealed class RasApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string DemoPassword = "Demo123!";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18-alpine").Build();

    // UseSetting, not ConfigureAppConfiguration: Program reads these while registering services.
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _database.GetConnectionString());
        builder.UseSetting("Seeding:DemoData", "true");
        builder.UseSetting("Seeding:DemoPassword", DemoPassword);
        builder.UseSetting("Locks:SimulatedLatencyMs", "0");
        builder.UseSetting("Locks:TimeoutSeconds", "1");
    }

    public async ValueTask InitializeAsync()
    {
        // Before Services is first touched: the host reads the container's connection string when it is built.
        await _database.StartAsync();

        // Also runs the demo seeder (EF Core's seeding hook).
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    public async Task<AccessTokenResponse> LoginAsync(string email)
    {
        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/identity/login", new LoginRequest(email, DemoPassword), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<AccessTokenResponse>(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException($"Login of {email} returned no tokens.");
    }

    public async Task<HttpClient> CreateClientAs(string email)
    {
        var tokens = await LoginAsync(email);
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        return client;
    }

    // A fresh scoped DbContext, to check (or arrange) rows directly in the database.
    public async Task<T> QueryDbAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        using var scope = Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
