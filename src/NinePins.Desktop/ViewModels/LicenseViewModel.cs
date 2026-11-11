using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// full license text of NinePins or of a third-party component, opened from the about page (ADR-0018);
/// title "License: Avalonia UI"
/// </summary>
public sealed class LicenseViewModel : PageViewModel
{
    private static readonly ILocalizable PageTitle = new Localized("LicenseView.Title");

    /// <param name="name">name of the program or component</param>
    /// <param name="license">SPDX identifier, e.g. "MIT"</param>
    /// <param name="text">full license text</param>
    public LicenseViewModel(string name, string license, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(license);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        Subtitle = new NotLocalized(name);
        License = license;
        Text = text;
    }

    public override ILocalizable Title => PageTitle;

    public override ILocalizable Subtitle { get; }

    public string License { get; }

    public string Text { get; }
}
