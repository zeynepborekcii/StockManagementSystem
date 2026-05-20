using Microsoft.Extensions.DependencyInjection;
using StockManagement.Application.Categories.Services;
using StockManagement.Application.Categories.Validators;
using StockManagement.Application.Customers.Services;
using StockManagement.Application.Customers.Validators;
using StockManagement.Application.Dashboard.Services;
using StockManagement.Application.Invoices.Services;
using StockManagement.Application.Notifications.Services;
using StockManagement.Application.Products.Services;
using StockManagement.Application.Products.Validators;
using StockManagement.Application.ReplenishmentRequests.Services;
using StockManagement.Application.ReplenishmentRequests.Validators;
using StockManagement.Application.StockMovements.Services;
using StockManagement.Application.StockMovements.Validators;
using StockManagement.Application.Suppliers.Services;
using StockManagement.Application.Suppliers.Validators;
using StockManagement.Application.WarehouseStocks.Services;
using StockManagement.Application.Warehouses.Services;
using StockManagement.Application.Warehouses.Validators;

namespace StockManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IReplenishmentRequestService, ReplenishmentRequestService>();
        services.AddScoped<IStockMovementService, StockMovementService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IWarehouseStockService, WarehouseStockService>();
        services.AddScoped<IWarehouseService, WarehouseService>();

        services.AddScoped<CategoryUpsertDtoValidator>();
        services.AddScoped<CustomerUpsertDtoValidator>();
        services.AddScoped<ProductUpsertDtoValidator>();
        services.AddScoped<ReplenishmentRequestValidator>();
        services.AddScoped<StockOperationDtoValidator>();
        services.AddScoped<SupplierUpsertDtoValidator>();
        services.AddScoped<WarehouseUpsertDtoValidator>();

        return services;
    }
}
