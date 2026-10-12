using System.Collections.Concurrent;
using System.Globalization;
using System.Resources;
using Microsoft.Extensions.Logging;

namespace NinePins.Desktop.I18n;

public class ResourceLocalizer : LocalizerBase
{
    /// <summary>
    /// maximum number of chained '%key%' forwardings; protects against forwarding cycles
    /// </summary>
    public const int MaxForwardingDepth = 8;

    private readonly IReadOnlyCollection<ResourceManager> _resourceManagers;
    private readonly ConcurrentDictionary<string, byte> _missingKeys = new();

    public ResourceLocalizer(ILogger<LocalizerBase> logger, params ResourceManager[] resmanager)
        : this(logger, CultureInfo.CurrentUICulture, resmanager)
    {
    }

    public ResourceLocalizer(ILogger<LocalizerBase> logger, CultureInfo culture, params ResourceManager[] resmanager)
        : base(logger, culture)
    {
        _resourceManagers = resmanager;
    }

    /// <summary>
    /// returns the localized text for given key or null-string if key is null and the key if localization is missing
    /// </summary>
    /// <returns>localized text</returns>
    /// <remarks>'%key%' as localized value is interpreted as link to 'key'</remarks>
    public override string? this[string? key]
    {
        get
        {
            if (string.IsNullOrEmpty(key))
                return null;

            string? str = Lookup(key, 0);
            if (string.IsNullOrWhiteSpace(str))
            {
                // log only once per key, the indexer is evaluated on every culture change and e.g. per grid row
                if (_missingKeys.TryAdd(key, 0))
                    _log.LogWarning("Localization for '{key}' not found", key);
                return key;
            }
            return str;
        }
    }

    /// <summary>
    /// searches all resource managers in order; a forwarding whose target is missing counts as not found,
    /// so the following resource managers are still searched
    /// </summary>
    private string? Lookup(string key, int depth)
    {
        if (depth > MaxForwardingDepth)
        {
            _log.LogWarning("Localization forwarding for '{key}' exceeds depth {depth}, probably a cycle", key, MaxForwardingDepth);
            return null;
        }

        foreach (var resman in _resourceManagers)
        {
            string? str = resman.GetString(key, CurrentUICulture);
            if (TryGetForwardingKey(str, out string? forwardingKey))
                str = Lookup(forwardingKey!, depth + 1);

            if (!string.IsNullOrWhiteSpace(str))
                return str;
        }

        return null;
    }
}
