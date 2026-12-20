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

    [Fact]
    public async Task Invalid_date_error_says_which_format_to_use()
    {
        var response = await _client.GetAsync("/api/sales/summary?from=01/02/2024");

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(["'01/02/2024' is not a valid date. Use yyyy-MM-dd."], problem.Errors["from"]);
    }

    [Fact]
    public async Task Blank_dates_are_treated_as_not_given()
    {
        var summary = await _client.GetFromJsonAsync<SalesSummary>("/api/sales/summary?from=&to=");

        Assert.NotNull(summary);
        Assert.Equal(330m, summary.TotalRevenue);
    }

    [Theory]
    [InlineData("from=0024-01-01&to=2024-12-31")]
    [InlineData("from=0024-01-01")]
    [InlineData("from=2014-01-01&to=2024-01-02")]
    public async Task Range_over_ten_years_is_a_bad_request(string query)
    {
        var response = await _client.GetAsync($"/api/sales/summary?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(["The date range can't be longer than 10 years."], problem.Errors["from"]);
    }

    [Fact]
    public async Task Range_of_exactly_ten_years_is_allowed()
    {
        var response = await _client.GetAsync("/api/sales/summary?from=2014-01-01&to=2024-01-01");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("from=yesterday")]
    [InlineData("to=2024-13-01")]
    [InlineData("from=01/02/2024")]
    [InlineData("to=03/04/2024")]
    [InlineData("from=2024-1-5")]
    public async Task Invalid_dates_are_a_bad_request(string query)
    {
        var response = await _client.GetAsync($"/api/sales/summary?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
