using Microsoft.EntityFrameworkCore;
using SalesDashboard.Web.Data;
using SalesDashboard.Web.ViewModels;

namespace SalesDashboard.Web.Services;

public class SalesSummaryService(SalesDbContext db) : ISalesSummaryService
{
    private const int TopProductCount = 5;
    private const int MaxRangeYears = 10;

    public async Task<SalesSummary> GetSummaryAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default)
    {
        var range = await ResolveRangeAsync(from, to, cancellationToken);
        if (range is null)
        {
            return SalesSummary.Empty;
        }

        var (start, end) = range.Value;

        // With no dates given we return everything, however far back it goes
        if ((from.HasValue || to.HasValue) && IsTooLong(start, end))
        {
            throw new DateRangeTooLongException(MaxRangeYears);
        }

        var sales = db.Sales
            .AsNoTracking()
            .Where(s => s.SaleDate >= start && s.SaleDate <= end);

        var totalRevenue = await sales.SumAsync(s => s.Quantity * s.UnitPrice, cancellationToken);
        var saleCount = await sales.CountAsync(cancellationToken);
        var unitsSold = await sales.SumAsync(s => s.Quantity, cancellationToken);

        var monthlyRows = await sales
            .GroupBy(s => new { s.SaleDate.Year, s.SaleDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Revenue = g.Sum(s => s.Quantity * s.UnitPrice) })
            .ToListAsync(cancellationToken);

        var byCategory = await sales
            .GroupBy(s => s.Product.Category)
            .Select(g => new { Name = g.Key, Revenue = g.Sum(s => s.Quantity * s.UnitPrice) })
            .OrderByDescending(x => x.Revenue)
            .ToListAsync(cancellationToken);

        var byRegion = await sales
            .GroupBy(s => s.Customer.Region.Name)
            .Select(g => new { Name = g.Key, Revenue = g.Sum(s => s.Quantity * s.UnitPrice) })
            .OrderByDescending(x => x.Revenue)
            .ToListAsync(cancellationToken);

        var topProducts = await sales
            .GroupBy(s => new { s.ProductId, s.Product.Name, s.Product.Category })
            .Select(g => new
            {
                g.Key.Name,
                g.Key.Category,
                Units = g.Sum(s => s.Quantity),
                Revenue = g.Sum(s => s.Quantity * s.UnitPrice),
            })
            .OrderByDescending(x => x.Revenue)
            .Take(TopProductCount)
            .ToListAsync(cancellationToken);

        var revenueByMonth = monthlyRows.ToDictionary(r => (r.Year, r.Month), r => r.Revenue);

        return new SalesSummary(
            start,
            end,
            totalRevenue,
            saleCount,
            unitsSold,
            saleCount == 0 ? 0m : Math.Round(totalRevenue / saleCount, 2),
            FillMonths(start, end, revenueByMonth),
            byCategory.Select(x => new NamedRevenue(x.Name, x.Revenue)).ToList(),
            byRegion.Select(x => new NamedRevenue(x.Name, x.Revenue)).ToList(),
            topProducts.Select(x => new ProductSales(x.Name, x.Category, x.Units, x.Revenue)).ToList());
    }

    // The year check comes first because AddYears throws if it goes past 9999
    private static bool IsTooLong(DateOnly start, DateOnly end) =>
        end.Year - start.Year >= MaxRangeYears && end > start.AddYears(MaxRangeYears);

    // If either end of the range is missing, use the first/last sale we have
    private async Task<(DateOnly Start, DateOnly End)?> ResolveRangeAsync(
        DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        if (from.HasValue && to.HasValue)
        {
            return (from.Value, to.Value);
        }

        var first = await db.Sales.MinAsync(s => (DateOnly?)s.SaleDate, cancellationToken);
        var last = await db.Sales.MaxAsync(s => (DateOnly?)s.SaleDate, cancellationToken);

        if (first is null || last is null)
        {
            return null;
        }

        var start = from ?? first.Value;
        var end = to ?? last.Value;

        // The date we were given can be outside the sales we have, which would put start after end
        if (start > end)
        {
            return from.HasValue ? (start, start) : (end, end);
        }

        return (start, end);
    }

    // Months with no sales still need a point on the chart
    private static List<MonthlyRevenue> FillMonths(
        DateOnly start, DateOnly end, Dictionary<(int Year, int Month), decimal> revenueByMonth)
    {
        var months = new List<MonthlyRevenue>();

        var firstMonth = new DateOnly(start.Year, start.Month, 1);
        var monthCount = (end.Year - start.Year) * 12 + end.Month - start.Month + 1;

        // Counting avoids stepping past December 9999, which DateOnly can't hold
        for (var i = 0; i < monthCount; i++)
        {
            var month = firstMonth.AddMonths(i);
            revenueByMonth.TryGetValue((month.Year, month.Month), out var revenue);
            months.Add(new MonthlyRevenue(month.Year, month.Month, revenue));
        }

        return months;
    }
}
