using Microsoft.AspNetCore.Mvc;
using SalesDashboard.Web.Services;
using SalesDashboard.Web.ViewModels;

namespace SalesDashboard.Web.Controllers.Api;

[ApiController]
[Route("api/sales")]
public class SalesController(ISalesSummaryService summaryService) : ControllerBase
{
    // GET /api/sales/summary?from=2025-01-01&to=2025-06-30
    [HttpGet("summary")]
    [ProducesResponseType(typeof(SalesSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SalesSummary>> GetSummary(
        [FromQuery, ModelBinder(typeof(IsoDateBinder))] DateOnly? from,
        [FromQuery, ModelBinder(typeof(IsoDateBinder))] DateOnly? to,
        CancellationToken cancellationToken)
    {
        if (from > to)
        {
            ModelState.AddModelError(nameof(from), "'from' must be on or before 'to'.");
            return ValidationProblem(ModelState);
        }

        try
        {
            return await summaryService.GetSummaryAsync(from, to, cancellationToken);
        }
        catch (DateRangeTooLongException ex)
        {
            ModelState.AddModelError(nameof(from), ex.Message);
            return ValidationProblem(ModelState);
        }
    }
}
