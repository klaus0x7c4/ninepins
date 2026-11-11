using System.Globalization;

namespace NinePins.Desktop.I18n;

/// <summary>
/// plural category of a number as defined by the Unicode CLDR plural rules; the category names are the
/// key suffixes of plural texts (<c>Key.One</c>, <c>Key.Other</c>)
/// </summary>
public enum PluralCategory
{
    One,
    Other,
}

/// <summary>
/// localized text depending on a count, e.g. "1 entry" / "3 entries": uses the key
/// <c>&lt;key&gt;.&lt;PluralCategory&gt;</c> of the plural category of <paramref name="count"/> in the UI language
/// and formats it with the count as <c>{0}</c> followed by the further arguments
/// </summary>
/// <remarks>
/// German and English only know "one" (exactly 1) and "other" (everything else, including 0). A UI language
/// with more categories (e.g. French: 0 is "one", Polish: "few", "many") needs its rule in
/// <see cref="Select"/>, further enum values and texts – or a switch to ICU MessageFormat; callers stay unchanged.
/// </remarks>
public class LocalizedPlural : ILocalizable
{
    private readonly string _key;
    private readonly long _count;
    private readonly object?[] _args;

    public LocalizedPlural(string key, long count, params object?[] args)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(args);

        _key = key;
        _count = count;
        _args = args;
    }

    /// <summary>
    /// plural category of an integer count in the given language
    /// </summary>
    public static PluralCategory Select(CultureInfo culture, long count)
    {
        ArgumentNullException.ThrowIfNull(culture);

        // CLDR rule of German and English (and the invariant culture): one = exactly 1
        return count == 1 ? PluralCategory.One : PluralCategory.Other;
    }

    public string? Get(ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        var key = $"{_key}.{Select(localizer.CurrentUICulture, _count)}";
        return new Localized(key, [_count, .. _args]).Get(localizer);
    }
}
