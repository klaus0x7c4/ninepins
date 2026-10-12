using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace NinePins.NHib;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// registers the <see cref="Database"/> as singleton; the database is migrated on app start
    /// (<see cref="Database.Migrate"/>)
    /// </summary>
    /// <param name="dataSource">path of the database file or <see cref="Database.InMemoryDataSource"/></param>
    public static IServiceCollection AddNinePinsPersistence(this IServiceCollection services, string dataSource)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataSource);

        services.AddSingleton(sp => new Database(dataSource, sp.GetRequiredService<ILoggerFactory>()));
        return services;
    }
}
