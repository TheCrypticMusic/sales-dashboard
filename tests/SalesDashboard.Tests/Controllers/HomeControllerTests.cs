using System.Net;
using SalesDashboard.Tests.TestHelpers;

namespace SalesDashboard.Tests.Controllers;

public class HomeControllerTests(SalesApiFactory factory) : IClassFixture<SalesApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Home_page_renders_the_dashboard()
    {
        var response = await _client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("<canvas id=\"monthly-chart\"", html);
        Assert.Contains("/js/dashboard.js", html);
    }

    [Fact]
    public async Task Chart_js_is_served_locally()
    {
        var response = await _client.GetAsync("/lib/chart.js/dist/chart.umd.min.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
