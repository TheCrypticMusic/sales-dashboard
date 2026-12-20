using Microsoft.EntityFrameworkCore;
using SalesDashboard.Web.Models;

namespace SalesDashboard.Web.Data.Seed;

// Two years of made-up sales so the dashboard has something to show.
// Fixed random seed means everyone gets the same numbers.
public static class SampleData
{
    private static readonly DateOnly FirstDay = new(2024, 1, 1);
    private static readonly DateOnly LastDay = new(2025, 12, 31);

    public static async Task SeedAsync(SalesDbContext db, CancellationToken cancellationToken = default)
    {
        // Checking sales isn't enough: they can be deleted while the rest is still there
        if (await db.Regions.AnyAsync(cancellationToken) || await db.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        var random = new Random(2024);

        var regions = new[] { "London", "South East", "Midlands", "North West", "Scotland" }
            .Select(name => new Region { Name = name })
            .ToList();

        var products = new List<Product>
        {
            new() { Name = "Laptop 14\"", Category = "Hardware", UnitPrice = 1099m },
            new() { Name = "Desktop Workstation", Category = "Hardware", UnitPrice = 1450m },
            new() { Name = "27\" Monitor", Category = "Hardware", UnitPrice = 289m },
            new() { Name = "Docking Station", Category = "Hardware", UnitPrice = 179m },
            new() { Name = "Office Suite Licence", Category = "Software", UnitPrice = 79m },
            new() { Name = "Antivirus (1 year)", Category = "Software", UnitPrice = 35m },
            new() { Name = "Accounting Package", Category = "Software", UnitPrice = 240m },
            new() { Name = "On-site Setup", Category = "Services", UnitPrice = 150m },
            new() { Name = "Support Contract (12 months)", Category = "Services", UnitPrice = 600m },
            new() { Name = "Data Migration", Category = "Services", UnitPrice = 450m },
            new() { Name = "Wireless Keyboard", Category = "Accessories", UnitPrice = 45m },
            new() { Name = "Wireless Mouse", Category = "Accessories", UnitPrice = 25m },
            new() { Name = "USB-C Hub", Category = "Accessories", UnitPrice = 39m },
            new() { Name = "Headset", Category = "Accessories", UnitPrice = 65m },
        };

        var customers = BuildCustomerNames(random, 40)
            .Select(name => new Customer { Name = name, Region = regions[random.Next(regions.Count)] })
            .ToList();

        var sales = new List<Sale>();

        for (var day = FirstDay; day <= LastDay; day = day.AddDays(1))
        {
            var salesToday = (int)Math.Round(random.Next(2, 7) * DemandFactor(day));

            for (var i = 0; i < salesToday; i++)
            {
                var product = products[random.Next(products.Count)];
                var quantity = QuantityFor(product.Category, random);

                // Bulk orders get a small discount
                var unitPrice = quantity >= 10 ? Math.Round(product.UnitPrice * 0.9m, 2) : product.UnitPrice;

                sales.Add(new Sale
                {
                    SaleDate = day,
                    Product = product,
                    Customer = customers[random.Next(customers.Count)],
                    Quantity = quantity,
                    UnitPrice = unitPrice,
                });
            }
        }

        db.Regions.AddRange(regions);
        db.Products.AddRange(products);
        db.Customers.AddRange(customers);
        db.Sales.AddRange(sales);

        await db.SaveChangesAsync(cancellationToken);
    }

    private static double DemandFactor(DateOnly day)
    {
        var factor = day.Month switch
        {
            11 or 12 => 1.4,
            8 => 0.75,
            1 => 0.85,
            _ => 1.0,
        };

        if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            factor *= 0.3;
        }

        // Second year grows a bit
        if (day.Year > FirstDay.Year)
        {
            factor *= 1.15;
        }

        return factor;
    }

    private static int QuantityFor(string category, Random random) => category switch
    {
        "Hardware" => random.Next(1, 6),
        "Software" => random.Next(1, 26),
        "Services" => random.Next(1, 3),
        _ => random.Next(1, 21),
    };

    private static List<string> BuildCustomerNames(Random random, int count)
    {
        string[] first = ["Harbour", "Oakfield", "Brightwater", "Kestrel", "Millbrook", "Redstone",
            "Ashford", "Lowther", "Greenway", "Fenwick", "Cobalt", "Thornbury"];
        string[] second = ["Engineering", "Logistics", "Dental", "Studios", "Consulting", "Retail",
            "Foods", "Lettings", "Architects", "Print"];

        var names = new HashSet<string>();
        while (names.Count < count)
        {
            names.Add($"{first[random.Next(first.Length)]} {second[random.Next(second.Length)]}");
        }

        return names.Order().ToList();
    }
}
