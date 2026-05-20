using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StockManagement.Infrastructure.Identity;
using StockManagement.Infrastructure.Persistence;

namespace StockManagement.Infrastructure.Extensions;

public static class ServiceProviderExtensions
{
    public static async Task InitialiseInfrastructureAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var seeder = scope.ServiceProvider.GetRequiredService<IdentityDataSeeder>();

        await dbContext.Database.MigrateAsync();
        await seeder.SeedAsync();
    }
}
