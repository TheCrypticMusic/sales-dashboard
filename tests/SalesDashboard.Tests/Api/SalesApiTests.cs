using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using SalesDashboard.Tests.TestHelpers;
using SalesDashboard.Web.ViewModels;

namespace SalesDashboard.Tests.Api;

public class SalesApiTests(SalesApiFactory factory) : IClassFixture<SalesApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Summary_returns_totals_for_all_sales()
    {
        var summary = await _client.GetFromJsonAsync<SalesSummary>("/api/sales/summary");

        Assert.NotNull(summary);
        Assert.Equal(330m, summary.TotalRevenue);
        Assert.Equal(3, summary.SaleCount);
        Assert.Equal(3, summary.Monthly.Count);
    }

    [Fact]
    public async Task Summary_applies_date_range_from_query_string()
    {
        var summary = await _client.GetFromJsonAsync<SalesSummary>("/api/sales/summary?from=2024-01-01&to=2024-01-31");

        Assert.NotNull(summary);
        Assert.Equal(130m, summary.TotalRevenue);
        Assert.Equal(new DateOnly(2024, 1, 1), summary.From);
    }

    [Fact]
    public async Task Summary_uses_camel_case_json()
    {
        var json = await _client.GetStringAsync("/api/sales/summary");

        Assert.Contains("\"totalRevenue\":", json);
        Assert.Contains("\"topProducts\":", json);
    }

    [Fact]
    public async Task From_after_to_is_a_bad_request()
    {
        var response = await _client.GetAsync("/api/sales/summary?from=2024-03-01&to=2024-01-01");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains("from", problem.Errors.Keys);
    }

    [Theory]
    [InlineData("from=yesterday")]
    [InlineData("to=2024-13-01")]
    public async Task Invalid_dates_are_a_bad_request(string query)
    {
        var response = await _client.GetAsync($"/api/sales/summary?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
