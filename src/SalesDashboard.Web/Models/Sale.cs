namespace SalesDashboard.Web.Models;

public class Sale
{
    public int Id { get; set; }
    public DateOnly SaleDate { get; set; }
    public int Quantity { get; set; }

    // Price at the time of sale, so later price changes don't rewrite history
    public decimal UnitPrice { get; set; }

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
}
