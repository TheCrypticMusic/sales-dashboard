# Sales Dashboard

A small sales dashboard I built in ASP.NET Core MVC (.NET 8). The data is in SQL Server and accessed with Entity Framework Core. The page gets its numbers from a JSON endpoint and draws the charts with Chart.js.

![Dashboard](docs/screenshots/dashboard.png)

The data is made up: two years of sales for a fictional IT supplier, generated when the app first starts.

## What's in it

- C#, ASP.NET Core MVC, .NET 8
- SQL Server 2022 (in Docker) with EF Core code-first migrations
- `GET /api/sales/summary`, which the page calls for everything it shows
- Plain HTML/CSS/JavaScript and Chart.js, no front-end framework
- xUnit tests, run by GitHub Actions on each push

The page shows total revenue, number of sales, units sold and average sale value, with revenue by month, by category and by region, and the top five products. You can filter by date range. It also works on a phone and follows the system dark mode setting.

## Running it

You need the .NET SDK (10.0.400 or later, see `global.json`), the .NET 8 runtime and Docker.

Start SQL Server:

```bash
cp .env.example .env    # then set MSSQL_SA_PASSWORD
docker compose up -d
```

Give the app the connection string, using the same password:

```bash
dotnet user-secrets set "ConnectionStrings:SalesDb" \
  "Server=localhost,1433;Database=SalesDashboard;User Id=sa;Password=<password>;TrustServerCertificate=True" \
  --project src/SalesDashboard.Web
```

Then run it and open http://localhost:5080:

```bash
dotnet run --project src/SalesDashboard.Web
```

In Development the app runs the migrations and seeds the sample data on startup, so there's no separate database step.

## Tests

```bash
dotnet test
node --test tests/js/*.test.js
```

The tests don't need SQL Server. The service tests use EF Core's in-memory provider with a small data set whose totals can be checked by hand. The API tests start the whole app with `WebApplicationFactory`. The JavaScript tests use Node's built-in test runner (Node 22 or later), so there's nothing to install.

## API

`GET /api/sales/summary?from=2025-01-01&to=2025-03-31`

`from` and `to` are optional, inclusive and in `yyyy-MM-dd` format. Leave them out to get everything. An invalid date, `from` after `to`, or a range longer than 10 years returns a 400 with the validation errors.

The response looks like this (lists cut down to one item):

```json
{
  "from": "2025-01-01",
  "to": "2025-03-31",
  "totalRevenue": 390205.0,
  "saleCount": 341,
  "unitsSold": 2001,
  "averageSaleValue": 1144.3,
  "monthly": [{ "year": 2025, "month": 1, "revenue": 94781.2 }],
  "byCategory": [{ "name": "Hardware", "revenue": 229641.0 }],
  "byRegion": [{ "name": "London", "revenue": 100654.7 }],
  "topProducts": [{ "name": "Desktop Workstation", "category": "Hardware", "unitsSold": 77, "revenue": 111650.0 }]
}
```

## Notes

- Each sale stores the price it was sold at instead of looking it up from the product, so changing a price later doesn't change old figures.
- Months with no sales still come back from the API as zero, so the line chart doesn't skip them.
- To change the model, add a migration with `dotnet ef migrations add <Name> --project src/SalesDashboard.Web --output-dir Data/Migrations`.
