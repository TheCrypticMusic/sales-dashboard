using Microsoft.EntityFrameworkCore;
using SalesDashboard.Tests.TestHelpers;
using SalesDashboard.Web.Data;
using SalesDashboard.Web.Data.Seed;

namespace SalesDashboard.Tests.Data;

public class SampleDataTests : IDisposable
{
    private readonly SalesDbContext _db = TestDb.Create();

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Seeds_an_empty_database()
    {
        await SampleData.SeedAsync(_db);

        Assert.Equal(5, await _db.Regions.CountAsync());
        Assert.Equal(14, await _db.Products.CountAsync());
        Assert.True(await _db.Sales.AnyAsync());
    }

    [Fact]
    public async Task Does_not_seed_again_when_only_the_sales_were_deleted()
    {
        await SampleData.SeedAsync(_db);
        _db.Sales.RemoveRange(_db.Sales);
        await _db.SaveChangesAsync();

        await SampleData.SeedAsync(_db);

        Assert.Equal(5, await _db.Regions.CountAsync());
        Assert.Equal(14, await _db.Products.CountAsync());
    }
}
