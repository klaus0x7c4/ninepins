using System.Runtime.CompilerServices;

namespace NinePins.Contracts.Validation;

/// <summary>
/// checks of domain rules shared by the entities
/// </summary>
internal static class Guard
{
    /// <summary>
    /// trims a required text and checks its length
    /// </summary>
    /// <exception cref="DomainValidationException"><paramref name="requiredError"/> if the text is empty,
    /// <paramref name="tooLongError"/> if it is longer than <paramref name="maxLength"/></exception>
    public static string RequiredText(string? value, int maxLength, ValidationError requiredError, ValidationError tooLongError)
    {
        var text = OptionalText(value, maxLength, tooLongError);
        return text ?? throw new DomainValidationException(requiredError);
    }

    /// <summary>
    /// trims an optional text and checks its length; an empty text becomes null
    /// </summary>
    /// <exception cref="DomainValidationException"><paramref name="tooLongError"/> if the text is longer than
    /// <paramref name="maxLength"/></exception>
    public static string? OptionalText(string? value, int maxLength, ValidationError tooLongError)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }
        if (text.Length > maxLength)
        {
            throw new DomainValidationException(tooLongError, maxLength);
        }
        return text;
    }

    /// <summary>
    /// number of lanes of a venue: unknown (null) or at least 1
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.LaneCountInvalid"/></exception>
    public static int? LaneCount(int? value)
    {
        return value < 1 ? throw new DomainValidationException(ValidationError.LaneCountInvalid) : value;
    }

    /// <summary>
    /// an undefined enum value is a programming error, not a user input error
    /// </summary>
    /// <remarks>property setters pass <c>nameof(Property)</c> as paramName, otherwise it is "value"</remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not defined</exception>
    public static TEnum Defined<TEnum>(TEnum value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, $"Undefined {typeof(TEnum).Name} value");
        }
        return value;
    }

    /// <inheritdoc cref="Defined{TEnum}(TEnum, string?)"/>
    public static TEnum? Defined<TEnum>(TEnum? value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
        where TEnum : struct, Enum
    {
        return value.HasValue ? Defined(value.Value, paramName) : null;
    }
}
