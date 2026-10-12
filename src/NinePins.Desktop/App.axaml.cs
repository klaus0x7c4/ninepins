using System.Globalization;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Converters;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;
using NinePins.Desktop.Views;
using NinePins.NHib;

namespace NinePins.Desktop;

public partial class App : Application
{
    private ServiceProvider? _services;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // the container is only built for the real app, not for the designer (no desktop lifetime there)
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _services = new ServiceCollection()
                .AddNinePinsDesktop(AppPaths.Default)
                .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
            desktop.Exit += (_, _) => _services.Dispose();

            NHibernateLogging.UseLoggerFactory(_services.GetRequiredService<ILoggerFactory>());

            // must be set before any XAML using the Resx markup extension is loaded
            InitializeLocalization(_services.GetRequiredService<ILocalizer>());

            desktop.MainWindow = new MainWindow
            {
                DataContext = _services.GetRequiredService<MainViewModel>(),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void InitializeLocalization(ILocalizer localizer)
    {
        Resx.Localizer = localizer;
        localizer.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ILocalizer.CurrentUICulture))
            {
                SetUICulture(localizer.CurrentUICulture);
            }
        };
        SetUICulture(localizer.CurrentUICulture);
    }

    /// <summary>
    /// sets the UI language only; date and number formats (CurrentCulture) keep the user's regional settings
    /// </summary>
    private static void SetUICulture(CultureInfo culture)
    {
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
    }
}

public class DebugConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
