namespace NinePins.Desktop.I18n;

/// <summary>
/// a text which is localized when it is displayed, e.g. a message created in a view model
/// </summary>
public interface ILocalizable
{
    string? Get(ILocalizer localizer);
}

/// <summary>
/// localized format text with arguments; arguments which are <see cref="ILocalizable"/> are localized as well
/// </summary>
public class Localized : ILocalizable
{
    private readonly string _key;
    private readonly object?[] _args;

    public Localized(string key, params object?[] args)
    {
        _key = key;
        _args = args;
    }

    public string? Get(ILocalizer loc)
    {
        string? format = loc[_key];
        if (format == null)
        {
            return null;
        }

        if (_args.Length == 0)
        {
            return format;
        }

        var args = new object?[_args.Length];
        for (int i = 0; i < _args.Length; i++)
        {
            args[i] = _args[i] is ILocalizable localizable ? localizable.Get(loc) : _args[i];
        }

        return loc.Format(format, args);
    }
}

/// <summary>
/// a fixed text which is not localized, e.g. a name entered by the user
/// </summary>
public class NotLocalized : ILocalizable
{
    private readonly string _value;

    public NotLocalized(string value)
    {
        _value = value;
    }

    public string? Get(ILocalizer loc)
    {
        return _value;
    }
}

/// <summary>
/// several localized texts in one line, separated by <c>separator</c> (e.g. " · ")
/// </summary>
public class LocalizedJoin : ILocalizable
{
    private readonly string _separator;
    private readonly IReadOnlyList<ILocalizable> _parts;

    public LocalizedJoin(string separator, IEnumerable<ILocalizable> parts)
    {
        ArgumentNullException.ThrowIfNull(separator);
        ArgumentNullException.ThrowIfNull(parts);

        _separator = separator;
        _parts = [.. parts];
    }

    public string? Get(ILocalizer loc)
    {
        return string.Join(_separator, _parts.Select(part => part.Get(loc)));
    }
}

/// <summary>
/// several localized texts, one per line, each optionally starting with <c>linePrefix</c> (e.g. a bullet)
/// </summary>
public class LocalizedLines : ILocalizable
{
    private readonly List<ILocalizable> _lines = [];
    private readonly string _linePrefix;

    public LocalizedLines() : this(string.Empty) { }

    public LocalizedLines(string linePrefix)
    {
        _linePrefix = linePrefix;
    }

    public void Add(string formatKey, params object?[] args)
    {
        _lines.Add(new Localized(formatKey, args));
    }

    public void Add(ILocalizable line)
    {
        _lines.Add(line);
    }

    public string? Get(ILocalizer loc)
    {
        return string.Join(Environment.NewLine, _lines.Select(line => _linePrefix + line.Get(loc)));
    }
}
