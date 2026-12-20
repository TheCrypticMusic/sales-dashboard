namespace SalesDashboard.Web.Services;

public class DateRangeTooLongException(int maxYears)
    : Exception($"The date range can't be longer than {maxYears} years.");
