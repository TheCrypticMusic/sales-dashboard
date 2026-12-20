using SalesDashboard.Tests.TestHelpers;
using SalesDashboard.Web.Data;
using SalesDashboard.Web.Models;
using SalesDashboard.Web.Services;
using SalesDashboard.Web.ViewModels;

namespace SalesDashboard.Tests.Services;

public class SalesSummaryServiceTests : IDisposable
{
    private readonly SalesDbContext _db = TestDb.Create();
    private readonly SalesSummaryService _service;

    public SalesSummaryServiceTests()
    {
        _service = new SalesSummaryService(_db);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Empty_database_returns_empty_summary()
    {
        var summary = await _service.GetSummaryAsync(null, null);

        Assert.Equal(SalesSummary.Empty, summary);
    }

    [Fact]
    public async Task No_range_given_covers_all_sales()
    {
        TestData.AddStandardSales(_db);

        var summary = await _service.GetSummaryAsync(null, null);

        Assert.Equal(new DateOnly(2024, 1, 10), summary.From);
        Assert.Equal(new DateOnly(2024, 3, 5), summary.To);
        Assert.Equal(330m, summary.TotalRevenue);
        Assert.Equal(3, summary.SaleCount);
        Assert.Equal(6, summary.UnitsSold);
        Assert.Equal(110m, summary.AverageSaleValue);
    }

    [Fact]
    public async Task No_range_given_is_not_limited_to_ten_years()
    {
        TestData.AddStandardSales(_db);
        var existing = _db.Sales.First();
        _db.Sales.Add(new Sale
        {
            SaleDate = new DateOnly(2010, 1, 1),
            CustomerId = existing.CustomerId,
            ProductId = existing.ProductId,
            Quantity = 1,
            UnitPrice = 10m,
        });
        await _db.SaveChangesAsync();

        var summary = await _service.GetSummaryAsync(null, null);

        Assert.Equal(new DateOnly(2010, 1, 1), summary.From);
        Assert.Equal(340m, summary.TotalRevenue);
    }

    [Fact]
    public async Task Monthly_includes_months_with_no_sales()
    {
        TestData.AddStandardSales(_db);

        var summary = await _service.GetSummaryAsync(null, null);

        Assert.Equal(
            [
                new MonthlyRevenue(2024, 1, 130m),
                new MonthlyRevenue(2024, 2, 0m),
                new MonthlyRevenue(2024, 3, 200m),
            ],
            summary.Monthly);
    }

    [Fact]
    public async Task Monthly_works_up_to_the_last_month_a_date_can_hold()
    {
        TestData.AddStandardSales(_db);

        var summary = await _service.GetSummaryAsync(new DateOnly(9999, 11, 1), DateOnly.MaxValue);

        Assert.Equal([new MonthlyRevenue(9999, 11, 0m), new MonthlyRevenue(9999, 12, 0m)], summary.Monthly);
    }

    [Fact]
    public async Task Date_range_filters_sales()
    {
        TestData.AddStandardSales(_db);

        var summary = await _service.GetSummaryAsync(new DateOnly(2024, 3, 1), new DateOnly(2024, 3, 31));

        Assert.Equal(200m, summary.TotalRevenue);
        Assert.Equal(1, summary.SaleCount);
        Assert.Single(summary.Monthly);
    }

    [Fact]
    public async Task Range_is_inclusive_of_both_ends()
    {
        TestData.AddStandardSales(_db);

        var summary = await _service.GetSummaryAsync(new DateOnly(2024, 1, 10), new DateOnly(2024, 1, 20));

        Assert.Equal(2, summary.SaleCount);
        Assert.Equal(130m, summary.TotalRevenue);
    }

    [Fact]
    public async Task Range_with_no_sales_returns_zeros_for_that_range()
    {
        TestData.AddStandardSales(_db);

        var summary = await _service.GetSummaryAsync(new DateOnly(2023, 6, 1), new DateOnly(2023, 6, 30));

        Assert.Equal(new DateOnly(2023, 6, 1), summary.From);
        Assert.Equal(0m, summary.TotalRevenue);
        Assert.Equal(0m, summary.AverageSaleValue);
        Assert.Empty(summary.TopProducts);
        Assert.Equal([new MonthlyRevenue(2023, 6, 0m)], summary.Monthly);
    }

    [Fact]
    public async Task Only_from_given_runs_to_last_sale()
    {
        TestData.AddStandardSales(_db);

        var summary = await _service.GetSummaryAsync(new DateOnly(2024, 1, 15), null);

        Assert.Equal(new DateOnly(2024, 3, 5), summary.To);
        Assert.Equal(300m, summary.TotalRevenue);
    }

    [Fact]
    public async Task Only_from_given_after_the_last_sale_returns_an_empty_day()
    {
        TestData.AddStandardSales(_db);
        var from = new DateOnly(2026, 1, 1);

        var summary = await _service.GetSummaryAsync(from, null);

        Assert.Equal(from, summary.From);
        Assert.Equal(from, summary.To);
        Assert.Equal(0, summary.SaleCount);
        Assert.Equal([new MonthlyRevenue(2026, 1, 0m)], summary.Monthly);
    }

    [Fact]
    public async Task Only_to_given_before_the_first_sale_returns_an_empty_day()
    {
        TestData.AddStandardSales(_db);
        var to = new DateOnly(2023, 6, 1);

        var summary = await _service.GetSummaryAsync(null, to);

        Assert.Equal(to, summary.From);
        Assert.Equal(to, summary.To);
        Assert.Equal(0, summary.SaleCount);
        Assert.Equal([new MonthlyRevenue(2023, 6, 0m)], summary.Monthly);
    }

    [Fact]
    public async Task Category_and_region_totals_are_ordered_by_revenue()
    {
        TestData.AddStandardSales(_db);

        var summary = await _service.GetSummaryAsync(null, null);

        Assert.Equal([new NamedRevenue("Software", 300m), new NamedRevenue("Hardware", 30m)], summary.ByCategory);
        Assert.Equal([new NamedRevenue("North", 230m), new NamedRevenue("South", 100m)], summary.ByRegion);
    }

    [Fact]
    public async Task Top_products_are_ranked_by_revenue_not_units()
    {
        TestData.AddStandardSales(_db);

        var summary = await _service.GetSummaryAsync(null, null);

        // Widget sold more units (3) but Licence made more money
        Assert.Equal(
            [
                new ProductSales("Licence", "Software", 3, 300m),
                new ProductSales("Widget", "Hardware", 3, 30m),
            ],
            summary.TopProducts);
    }

    [Fact]
    public async Task Top_products_are_limited_to_five()
    {
        var region = new Region { Name = "North" };
        var customer = new Customer { Name = "Acme", Region = region };

        for (var i = 1; i <= 7; i++)
        {
            var product = new Product { Name = $"Product {i}", Category = "Hardware", UnitPrice = i };
            _db.Sales.Add(new Sale
            {
                SaleDate = new DateOnly(2024, 1, 1),
                Customer = customer,
                Product = product,
                Quantity = 1,
                UnitPrice = i,
            });
        }
        await _db.SaveChangesAsync();

        var summary = await _service.GetSummaryAsync(null, null);

        Assert.Equal(5, summary.TopProducts.Count);
        Assert.Equal("Product 7", summary.TopProducts[0].Name);
    }

    [Fact]
    public async Task Revenue_uses_the_price_paid_not_the_current_list_price()
    {
        var product = new Product { Name = "Widget", Category = "Hardware", UnitPrice = 50m };
        _db.Sales.Add(new Sale
        {
            SaleDate = new DateOnly(2024, 1, 1),
            Customer = new Customer { Name = "Acme", Region = new Region { Name = "North" } },
            Product = product,
            Quantity = 2,
            UnitPrice = 40m,
        });
        await _db.SaveChangesAsync();

        var summary = await _service.GetSummaryAsync(null, null);

        Assert.Equal(80m, summary.TotalRevenue);
    }
}
