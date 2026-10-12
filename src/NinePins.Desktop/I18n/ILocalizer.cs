using System.ComponentModel;
using System.Globalization;

namespace NinePins.Desktop.I18n;

/// <summary>
/// provides localized texts for the current UI culture; raises PropertyChanged for
/// <see cref="CurrentUICulture"/> and the indexer when the culture changes
/// </summary>
public interface ILocalizer : INotifyPropertyChanged
{
    /// <summary>
    /// localizes a string key, an <see cref="ILocalizable"/> or an enum value (key 'EnumName.ValueName')
    /// </summary>
    string? Get(object? key);

    /// <summary>
    /// localizes the key 'prefix.key'; returns null if <paramref name="key"/> is null or empty
    /// </summary>
    string? Get(string prefix, string? key);

    /// <summary>
    /// returns the localized text for given key, null if key is null or empty and the key itself if the
    /// localization is missing
    /// </summary>
    string? this[string? key] { get; }

    CultureInfo CurrentUICulture { get; }

    /// <summary>
    /// formats a localized text with <see cref="CultureInfo.CurrentCulture"/> (the user's regional settings,
    /// not the UI language); returns <paramref name="format"/> unchanged
    /// if it is not a valid format string for the given arguments
    /// </summary>
    string Format(string format, params object?[] args);
}
