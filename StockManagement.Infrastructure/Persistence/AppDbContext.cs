using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StockManagement.Domain.Entities.Categories;
using StockManagement.Domain.Entities.Customers;
using StockManagement.Domain.Entities.Identity;
using StockManagement.Domain.Entities.Invoices;
using StockManagement.Domain.Entities.Notifications;
using StockManagement.Domain.Entities.Products;
using StockManagement.Domain.Entities.ReplenishmentRequests;
using StockManagement.Domain.Entities.Security;
using StockManagement.Domain.Entities.Stock;
using StockManagement.Domain.Entities.Suppliers;
using StockManagement.Domain.Entities.Warehouses;

namespace StockManagement.Infrastructure.Persistence;

public sealed class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Warehouse> Warehouses => Set<Warehouse>();

    public DbSet<WarehouseStock> WarehouseStocks => Set<WarehouseStock>();

    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    public DbSet<Invoice> Invoices => Set<Invoice>();

    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();

    public DbSet<Supplier> Suppliers => Set<Supplier>();

    public DbSet<ReplenishmentRequest> ReplenishmentRequests => Set<ReplenishmentRequest>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<UserWarehouseMapping> UserWarehouseMappings => Set<UserWarehouseMapping>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
