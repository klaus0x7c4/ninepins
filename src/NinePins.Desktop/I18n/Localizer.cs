using System.Globalization;
using System.Resources;
using Microsoft.Extensions.Logging;

namespace NinePins.Desktop.I18n;

/// <summary>
/// the application's localizer, based on the resources in Texts.resx (neutral = en-US) and Texts.de.resx
/// </summary>
public class Localizer : ResourceLocalizer
{
    private static readonly IReadOnlyList<CultureInfo> AllSupportedCultures =
        [.. new[] { "de-DE", "en-US" }.Select(CultureInfo.GetCultureInfo)];

    /// <summary>
    /// used if the requested culture's language is not supported; matches the neutral resources (NeutralLanguage)
    /// </summary>
    private static readonly CultureInfo FallbackCulture = CultureInfo.GetCultureInfo("en-US");

    public Localizer(ILogger<LocalizerBase> logger)
        : base(logger,
              GetSupportedCulture(CultureInfo.CurrentUICulture),
              new ResourceManager(typeof(Localizer).Namespace + ".Texts", typeof(Localizer).Assembly))
    {
    }

    public IReadOnlyList<CultureInfo> SupportedCultures => AllSupportedCultures;

    /// <summary>
    /// maps any culture to an instance of <see cref="SupportedCultures"/>: exact match first, then same
    /// language (e.g. de-AT => de-DE), otherwise en-US
    /// </summary>
    public static CultureInfo GetSupportedCulture(CultureInfo culture)
    {
        return AllSupportedCultures.FirstOrDefault(c => c.Name == culture.Name)
            ?? AllSupportedCultures.FirstOrDefault(c => c.TwoLetterISOLanguageName == culture.TwoLetterISOLanguageName)
            ?? FallbackCulture;
    }
}
