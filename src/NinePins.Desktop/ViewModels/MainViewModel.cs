using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    /// <summary>
    /// for the designer only (Design.DataContext); the app resolves the view model from the DI container
    /// </summary>
    public MainViewModel() : this(new Localizer(NullLogger<LocalizerBase>.Instance)) { }

    public MainViewModel(Localizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        Localizer = localizer;
    }

    [ObservableProperty]
    public partial string Greeting { get; set; } = "Welcome to Avalonia!";

    public Localizer Localizer { get; }
}
