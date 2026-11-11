using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a row in the list of third-party components on the about page
/// </summary>
public sealed class ThirdPartyComponentItem
{
    public ThirdPartyComponentItem(ThirdPartyComponent component)
    {
        ArgumentNullException.ThrowIfNull(component);

        Component = component;
        Kind = new Localized($"{nameof(ThirdPartyComponentKind)}.{component.Kind}");
        UrlText = component.Url.Host.Replace("www.", string.Empty, StringComparison.Ordinal)
            + component.Url.AbsolutePath.TrimEnd('/');
    }

    public ThirdPartyComponent Component { get; }

    public string Name => Component.Name;

    /// <summary>
    /// "Library" or "Font"
    /// </summary>
    public ILocalizable Kind { get; }

    public string Version => Component.Version;

    public string License => Component.License;

    public Uri Url => Component.Url;

    /// <summary>
    /// the project page without scheme, "www." and trailing slash, e.g. "github.com/jpt/barlow"
    /// </summary>
    public string UrlText { get; }
}
