namespace SalesDashboard.Web.ViewModels;

public record SalesSummary(
    DateOnly? From,
    DateOnly? To,
    decimal TotalRevenue,
    int SaleCount,
    int UnitsSold,
    decimal AverageSaleValue,
    IReadOnlyList<MonthlyRevenue> Monthly,
    IReadOnlyList<NamedRevenue> ByCategory,
    IReadOnlyList<NamedRevenue> ByRegion,
    IReadOnlyList<ProductSales> TopProducts)
{
    public static SalesSummary Empty { get; } = new(null, null, 0m, 0, 0, 0m, [], [], [], []);
}

public record MonthlyRevenue(int Year, int Month, decimal Revenue);

public record NamedRevenue(string Name, decimal Revenue);

public record ProductSales(string Name, string Category, int UnitsSold, decimal Revenue);
