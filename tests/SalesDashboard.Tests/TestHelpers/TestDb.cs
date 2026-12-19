using Microsoft.EntityFrameworkCore;
using SalesDashboard.Web.Data;

namespace SalesDashboard.Tests.TestHelpers;

public static class TestDb
{
    public static SalesDbContext Create()
    {
        var options = new DbContextOptionsBuilder<SalesDbContext>()
            .UseInMemoryDatabase($"sales-tests-{Guid.NewGuid()}")
            .Options;

        return new SalesDbContext(options);
    }
}
