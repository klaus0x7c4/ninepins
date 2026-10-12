using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;

namespace NinePins.Desktop.I18n;

public abstract class LocalizerBase : ObservableObject, ILocalizer
{
    protected readonly ILogger _log;
    private CultureInfo _currentUICulture;

    protected LocalizerBase(ILogger<LocalizerBase> logger) : this(logger, CultureInfo.CurrentUICulture) { }
    protected LocalizerBase(ILogger<LocalizerBase> logger, CultureInfo culture)
    {
        _log = logger;
        _currentUICulture = culture;
    }

    /// <summary>
    /// returns the localized text for given key, null if key is null or empty and the key itself if the
    /// localization is missing
    /// </summary>
    /// <returns>localized text</returns>
    /// <remarks>'%key%' as localized value is interpreted as link to 'key'</remarks>
    public abstract string? this[string? key] { get; }

    public CultureInfo CurrentUICulture
    {
        get { return _currentUICulture; }
        set
        {
            // a two-way binding (e.g. ComboBox.SelectedItem) may push null when its selection is cleared
            if (value is null)
            {
                _log.LogWarning("Localization.CurrentCulture: null is ignored");
                return;
            }

            if (SetProperty(ref _currentUICulture, value))
            {
                if (_log.IsEnabled(LogLevel.Debug))
                {
                    _log.LogDebug("Localization.CurrentCulture changed: {value}", value);
                }
                OnPropertyChanged("Item"); // indexer name is not 'Item[]' as it is in WPF.
            }
        }
    }

    public virtual string Format(string format, params object?[] args)
    {
        try
        {
            // formats follow the user's regional settings, not the UI language (see Q40)
            return string.Format(CultureInfo.CurrentCulture, format, args);
        }
        catch (FormatException ex)
        {
            _log.LogWarning(ex, "Invalid format string '{format}' for {count} argument(s)", format, args.Length);
            return format;
        }
    }

    /// <summary>
    /// implements custom conventions to convert non-string keys to a string key: <see cref="ILocalizable"/>
    /// localizes itself, enum values use the key 'EnumName.ValueName'; other objects return null
    /// </summary>
    /// <param name="key">string key or object which can be converted to a key</param>
    /// <returns>localized text</returns>
    public virtual string? Get(object? key)
    {
        return key switch
        {
            null => null,
            string keyString => this[keyString],
            ILocalizable localizable => localizable.Get(this),
            Enum => Get(key.GetType().Name, key.ToString()),
            _ => null,
        };
    }

    public virtual string? Get(string prefix, string? key)
    {
        if (string.IsNullOrEmpty(key))
            return null;

        return this[prefix + "." + key];
    }

    /// <summary>
    /// checks if value is formatted like '%forwarding.key%' and if true returns the plain key 'forwarding.key'
    /// </summary>
    protected static bool TryGetForwardingKey(string? value, out string? forwardingKey)
    {
        if (value is { Length: > 2 } && value.StartsWith('%') && value.EndsWith('%'))
        {
            forwardingKey = value[1..^1];
            return true;
        }

        forwardingKey = null;
        return false;
    }
}
