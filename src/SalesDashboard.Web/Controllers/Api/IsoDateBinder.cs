using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SalesDashboard.Web.Controllers.Api;

// The default binder also accepts 01/02/2024 and reads it as 2 January
public class IsoDateBinder : IModelBinder
{
    private const string Format = "yyyy-MM-dd";

    public Task BindModelAsync(ModelBindingContext context)
    {
        var result = context.ValueProvider.GetValue(context.ModelName);
        if (result == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        context.ModelState.SetModelValue(context.ModelName, result);

        var value = result.FirstValue;
        if (string.IsNullOrWhiteSpace(value))
        {
            context.Result = ModelBindingResult.Success(null);
        }
        else if (DateOnly.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            context.Result = ModelBindingResult.Success(date);
        }
        else
        {
            context.ModelState.TryAddModelError(context.ModelName, $"'{value}' is not a valid date. Use {Format}.");
        }

        return Task.CompletedTask;
    }
}
