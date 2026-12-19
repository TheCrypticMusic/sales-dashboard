using SalesDashboard.Web.ViewModels;

namespace SalesDashboard.Web.Services;

public interface ISalesSummaryService
{
    Task<SalesSummary> GetSummaryAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default);
}
