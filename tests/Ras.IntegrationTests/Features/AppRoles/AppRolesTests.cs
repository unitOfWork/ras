using System.Net;
using System.Net.Http.Json;
using Ras.Application.Features.AppRoles.Models;
using Ras.IntegrationTests.Common;
using Xunit;

namespace Ras.IntegrationTests.Features.AppRoles;

public class AppRolesTests(RasApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetAll_AsAdmin_ReturnsTheTenantRoles()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");

        var roles = await admin.GetFromJsonAsync<List<AppRoleDto>>("/api/v1/app-roles", Ct);

        Assert.Subset(roles!.Select(role => role.Name).ToHashSet(), new HashSet<string> { "Management", "Staff" });
    }

    [Fact]
    public async Task GetAll_AsEmployee_Returns403()
    {
        using var employee = await factory.CreateClientAs("employee@salto-demo.com");

        var response = await employee.GetAsync("/api/v1/app-roles", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
