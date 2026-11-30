using HomeSensors.Model.Utilities.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace HomeSensors.Model.Utilities;

public static class DependencyInjection
{
    public static IServiceCollection AddUtilityServices(this IServiceCollection services)
    {
        services.AddScoped<UtilityRepository>();
        services.AddScoped<UtilityBillRepository>();

        return services;
    }
}
