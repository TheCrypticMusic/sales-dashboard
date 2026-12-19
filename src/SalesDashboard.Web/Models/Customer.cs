namespace SalesDashboard.Web.Models;

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public int RegionId { get; set; }
    public Region Region { get; set; } = null!;

    public List<Sale> Sales { get; set; } = new();
}
