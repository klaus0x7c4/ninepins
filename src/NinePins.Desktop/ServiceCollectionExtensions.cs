using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;
using NinePins.NHib;
using Serilog;

namespace NinePins.Desktop;

internal static class ServiceCollectionExtensions
{
    /// <summary>
    /// registers all services of the desktop app; logging uses the static Serilog logger
    /// (<see cref="Log.Logger"/>), which is configured in <see cref="Program.Main"/>
    /// </summary>
    public static IServiceCollection AddNinePinsDesktop(this IServiceCollection services, AppPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        services.AddLogging(builder => builder.AddSerilog(dispose: false));
        services.AddSingleton(paths);
        services.AddSingleton(TimeProvider.System);

        services.AddSingleton<Localizer>();
        services.AddSingleton<ILocalizer>(sp => sp.GetRequiredService<Localizer>());

        services.AddNinePinsPersistence(paths.DatabaseFile);

        services.AddTransient<MainViewModel>();

        return services;
    }
}
