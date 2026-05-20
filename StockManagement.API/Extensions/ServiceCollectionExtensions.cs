using Microsoft.Extensions.DependencyInjection;
using StockManagement.API.Security;

namespace StockManagement.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddScoped<IOperationalAccessScopeProvider, OperationalAccessScopeProvider>();

        return services;
    }
}
