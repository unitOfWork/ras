using Xunit;

namespace Ras.IntegrationTests.Persistence.Repositories;

public class DoorRepositoryTests
{
    // T-13: needs the Testcontainers PostgreSQL fixture. Seed two tenants; for the user, a granted door, an ungranted one,
    // a granted but deleted one, and another tenant's door granted through a same-named role: only the first is returned.
    [Fact(Skip = "T-13: PostgreSQL integration fixture not set up yet.")]
    public void GetOpenableByUser_ReturnsOnlyGrantedLiveSameTenantDoors()
    {
    }
}
