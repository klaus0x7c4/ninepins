using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Fonts;

namespace NinePins.Desktop.Themes;

/// <summary>
/// the embedded fonts of the app (ADR-0016): Atkinson Hyperlegible for text, Barlow Semi Condensed for
/// headings; static font files only, Avalonia does not support variable fonts
/// </summary>
internal sealed class NinePinsFonts : EmbeddedFontCollection
{
    public const string TextFamily = "fonts:NinePins#Atkinson Hyperlegible";

    public NinePinsFonts() : base(
        new Uri("fonts:NinePins", UriKind.Absolute),
        new Uri("avares://NinePins.Desktop/Assets/Fonts", UriKind.Absolute))
    {
    }
}

internal static class NinePinsFontsExtensions
{
    /// <summary>
    /// registers the embedded fonts and makes the text font the default of all controls
    /// </summary>
    public static AppBuilder WithNinePinsFonts(this AppBuilder appBuilder)
    {
        return appBuilder
            .ConfigureFonts(fontManager => fontManager.AddFontCollection(new NinePinsFonts()))
            .With(new FontManagerOptions { DefaultFamilyName = NinePinsFonts.TextFamily });
    }
}
