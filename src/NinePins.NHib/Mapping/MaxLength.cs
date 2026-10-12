using System.Reflection;

namespace NinePins.NHib.Mapping;

/// <summary>
/// maximum lengths of string properties, taken from the limits of the entities (ADR-0011)
/// </summary>
internal static class MaxLength
{
    /// <summary>
    /// the constant <c>Max&lt;Property&gt;Length</c> of the entity, e.g. <c>Venue.MaxTownLength</c>;
    /// properties ending with "Name" fall back to <c>MaxNameLength</c> (e.g. <c>Player.FirstName</c>)
    /// </summary>
    /// <exception cref="InvalidOperationException">the entity has no such constant</exception>
    public static int Of(Type entityType, string propertyName)
    {
        var field = Find(entityType, $"Max{propertyName}Length")
            ?? (propertyName.EndsWith("Name", StringComparison.Ordinal) ? Find(entityType, "MaxNameLength") : null);
        return field?.GetRawConstantValue() is int length
            ? length
            : throw new InvalidOperationException($"{entityType.Name} has no maximum length constant for {propertyName}");
    }

    private static FieldInfo? Find(Type entityType, string name)
    {
        var field = entityType.GetField(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        return field is { IsLiteral: true } ? field : null;
    }
}
