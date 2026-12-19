using SalesDashboard.Web.Data;
using SalesDashboard.Web.Models;

namespace SalesDashboard.Tests.TestHelpers;

// Small, hand-checkable data set shared by the service and API tests.
//
//   2024-01-10  Acme (North)    Widget   3 x 10   =  30
//   2024-01-20  Bolt (South)    Licence  1 x 100  = 100
//   2024-03-05  Acme (North)    Licence  2 x 100  = 200
//
// Total 330 over 3 sales and 6 units. Nothing sold in February.
public static class TestData
{
    public static void AddStandardSales(SalesDbContext db)
    {
        var north = new Region { Name = "North" };
        var south = new Region { Name = "South" };

        var acme = new Customer { Name = "Acme", Region = north };
        var bolt = new Customer { Name = "Bolt", Region = south };

        var widget = new Product { Name = "Widget", Category = "Hardware", UnitPrice = 10m };
        var licence = new Product { Name = "Licence", Category = "Software", UnitPrice = 100m };

        db.Sales.AddRange(
            new Sale { SaleDate = new DateOnly(2024, 1, 10), Customer = acme, Product = widget, Quantity = 3, UnitPrice = 10m },
            new Sale { SaleDate = new DateOnly(2024, 1, 20), Customer = bolt, Product = licence, Quantity = 1, UnitPrice = 100m },
            new Sale { SaleDate = new DateOnly(2024, 3, 5), Customer = acme, Product = licence, Quantity = 2, UnitPrice = 100m });

        db.SaveChanges();
    }
}
