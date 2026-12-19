using Microsoft.EntityFrameworkCore;
using SalesDashboard.Web.Data;
using SalesDashboard.Web.Data.Seed;
using SalesDashboard.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<SalesDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SalesDb")));

builder.Services.AddScoped<ISalesSummaryService, SalesSummaryService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Keeps local setup to one step: run the app and the database is ready
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<SalesDbContext>();
    await db.Database.MigrateAsync();
    await SampleData.SeedAsync(db);
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Lets the test project use WebApplicationFactory<Program>
public partial class Program;
