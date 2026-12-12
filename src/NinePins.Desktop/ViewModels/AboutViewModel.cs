using System.Globalization;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// about page (ADR-0018): program, version, author, license, support information and the shipped
/// third-party components; opened from the settings and from the version in the footer
/// </summary>
public sealed partial class AboutViewModel : PageViewModel
{
    private const string AppLicense = "MIT";

    private static readonly ILocalizable PageTitle = new Localized("AboutView.Title");
    private static readonly ILocalizable CopyText = new Localized("AboutView.Copy");
    private static readonly ILocalizable CopiedText = new Localized("AboutView.Copied");

    private readonly SupportInfo _supportInfo;
    private readonly IClipboardService _clipboard;
    private readonly ILauncherService _launcher;
    private readonly NavigationService _navigation;
    private readonly ILogger<AboutViewModel> _log;

    public AboutViewModel(
        SupportInfo supportInfo,
        AppPaths paths,
        IClipboardService clipboard,
        ILauncherService launcher,
        NavigationService navigation,
        ILogger<AboutViewModel> log)
    {
        ArgumentNullException.ThrowIfNull(supportInfo);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(clipboard);
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(log);

        _supportInfo = supportInfo;
        _clipboard = clipboard;
        _launcher = launcher;
        _navigation = navigation;
        _log = log;

        DataDirectorySource = paths.Source;
        DataDirectory = paths.DataDirectory;
        LogDirectory = paths.LogDirectory;
        Components = [.. EmbeddedLicenses.Components.Select(component => new ThirdPartyComponentItem(component))];
    }

    public override ILocalizable Title => PageTitle;

    /// <summary>
    /// e.g. "0.4.0-dev"
    /// </summary>
    public string Version => _supportInfo.Version.Version;

    /// <summary>
    /// commit and build date, e.g. "Build 7f561d0, 05.11.2026"; null if neither is known
    /// </summary>
    public ILocalizable? Build => (_supportInfo.Version.Commit, _supportInfo.Version.BuildDate) switch
    {
        ({ } commit, { } date) => new Localized("AboutView.Build", commit, date),
        ({ } commit, null) => new Localized("AboutView.BuildCommit", commit),
        (null, { } date) => new Localized("AboutView.BuiltOn", date),
        _ => null,
    };

    public static string Author =>
        typeof(AboutViewModel).Assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? string.Empty;

    public static string Copyright =>
        typeof(AboutViewModel).Assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? string.Empty;

    public static string ProjectUrl =>
        typeof(AboutViewModel).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "ProjectUrl")?.Value ?? string.Empty;

    public static string License => AppLicense;

    public static string Runtime => SupportInfo.Runtime;

    public static string OperatingSystem => SupportInfo.OperatingSystem;

    public static string Languages => SupportInfo.Languages;

    public static string SchemaVersion => SupportInfo.SchemaVersion.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// standard or portable mode with its reason (ADR-0019)
    /// </summary>
    public DataDirectorySource DataDirectorySource { get; }

    /// <summary>
    /// folder of the database and the backups
    /// </summary>
    public string DataDirectory { get; }

    public string LogDirectory { get; }

    /// <summary>
    /// text of the copy button: "Copy", after copying "Copied"
    /// </summary>
    public ILocalizable CopySupportInfoButtonText => SupportInfoCopied ? CopiedText : CopyText;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CopySupportInfoButtonText))]
    public partial bool SupportInfoCopied { get; private set; }

    /// <summary>
    /// the shipped libraries and fonts, sorted by name
    /// </summary>
    public IReadOnlyList<ThirdPartyComponentItem> Components { get; }

    [RelayCommand]
    private Task ShowAppLicenseAsync()
    {
        return _navigation.NavigateToAsync(new LicenseViewModel("NinePins", AppLicense, EmbeddedLicenses.AppLicenseText));
    }

    [RelayCommand]
    private Task ShowLicenseAsync(ThirdPartyComponentItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var component = item.Component;
        return _navigation.NavigateToAsync(new LicenseViewModel(component.Name, component.License, EmbeddedLicenses.GetLicenseText(component)));
    }

    /// <summary>
    /// version, runtime, operating system, languages and schema, as in the details of an error message;
    /// without the folders, which contain the user name
    /// </summary>
    [RelayCommand]
    private async Task CopySupportInfoAsync()
    {
        await _clipboard.SetTextAsync(_supportInfo.GetText());
        SupportInfoCopied = true;
    }

    [RelayCommand]
    private Task OpenDataDirectoryAsync() => OpenFolderAsync(DataDirectory);

    [RelayCommand]
    private Task OpenLogDirectoryAsync() => OpenFolderAsync(LogDirectory);

    private async Task OpenFolderAsync(string path)
    {
        if (!await _launcher.OpenFolderAsync(path))
        {
            _log.LogWarning("The folder {Folder} could not be opened", path);
        }
    }
}
