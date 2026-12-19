using Microsoft.EntityFrameworkCore;
using SalesDashboard.Web.Models;

namespace SalesDashboard.Web.Data;

public class SalesDbContext(DbContextOptions<SalesDbContext> options) : DbContext(options)
{
    public DbSet<Region> Regions => Set<Region>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Sale> Sales => Set<Sale>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Region>(region =>
        {
            region.Property(r => r.Name).HasMaxLength(100);
            region.HasIndex(r => r.Name).IsUnique();
        });

        modelBuilder.Entity<Customer>(customer =>
        {
            customer.Property(c => c.Name).HasMaxLength(200);
        });

        modelBuilder.Entity<Product>(product =>
        {
            product.Property(p => p.Name).HasMaxLength(200);
            product.Property(p => p.Category).HasMaxLength(100);
            product.Property(p => p.UnitPrice).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Sale>(sale =>
        {
            sale.Property(s => s.UnitPrice).HasPrecision(18, 2);
            sale.HasIndex(s => s.SaleDate);

            sale.HasOne(s => s.Customer)
                .WithMany(c => c.Sales)
                .OnDelete(DeleteBehavior.Restrict);

            sale.HasOne(s => s.Product)
                .WithMany(p => p.Sales)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
