using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// an entry of a selection list for an optional enum value; <see cref="Value"/> null is "not specified"
/// </summary>
public sealed record Choice<T>(T? Value, ILocalizable Text) : IChoice
    where T : struct, Enum
{
    private static readonly ILocalizable NotSpecifiedText = new Localized("Common.NotSpecified");

    /// <summary>
    /// "not specified" followed by every value of <typeparamref name="T"/> with its text
    /// "&lt;EnumName&gt;.&lt;Value&gt;"
    /// </summary>
    public static IReadOnlyList<Choice<T>> All { get; } =
    [
        new(null, NotSpecifiedText),
        .. Enum.GetValues<T>().Select(value => new Choice<T>(value, new Localized($"{typeof(T).Name}.{value}"))),
    ];

    /// <summary>
    /// every value of <typeparamref name="T"/> without "not specified", for a required value
    /// </summary>
    public static IReadOnlyList<Choice<T>> Values { get; } = [.. All.Skip(1)];

    /// <summary>
    /// the value of an entry of <see cref="Values"/>, for a required value
    /// </summary>
    /// <exception cref="InvalidOperationException">"not specified" is chosen</exception>
    public T RequiredValue => Value ?? throw new InvalidOperationException($"No {typeof(T).Name} chosen for a required value");

    /// <summary>
    /// the entry of <paramref name="value"/> in <see cref="All"/>
    /// </summary>
    public static Choice<T> For(T? value) => All.Single(choice => Equals(choice.Value, value));

    // the record's generated ToString reads every property, so RequiredValue would throw for "not
    // specified"; Avalonia's ComboBox calls ToString for its text search
    public override string ToString() => Value?.ToString() ?? string.Empty;
}
