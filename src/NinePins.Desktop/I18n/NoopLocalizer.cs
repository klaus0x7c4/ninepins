using System.ComponentModel;
using System.Globalization;

namespace NinePins.Desktop.I18n;

/// <summary>
/// returns keys instead of localized texts; used by the designer as long as no real localizer is set
/// </summary>
public class NoopLocalizer : ILocalizer
{
    public string? this[string? key] => string.IsNullOrEmpty(key) ? null : key;

    public CultureInfo CurrentUICulture => CultureInfo.InvariantCulture;

#pragma warning disable CS0067
    public event PropertyChangedEventHandler? PropertyChanged;
#pragma warning restore CS0067

    public string? Get(object? key)
    {
        return key switch
        {
            string keyString => this[keyString],
            ILocalizable localizable => localizable.Get(this),
            Enum => Get(key.GetType().Name, key.ToString()),
            _ => null,
        };
    }

    public string? Get(string prefix, string? key)
    {
        return string.IsNullOrEmpty(key) ? null : $"{prefix}.{key}";
    }

    public string Format(string format, params object?[] args)
    {
        try
        {
            return string.Format(CultureInfo.CurrentCulture, format, args);
        }
        catch (FormatException)
        {
            return format;
        }
    }
}
