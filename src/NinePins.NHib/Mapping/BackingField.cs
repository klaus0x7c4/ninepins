using System.Reflection;

namespace NinePins.NHib.Mapping;

/// <summary>
/// backing fields of entity properties, named <c>_camelCase</c> (code conventions)
/// </summary>
internal static class BackingField
{
    /// <returns>the field <c>_propertyName</c> of <paramref name="type"/> or one of its base types, or null</returns>
    public static FieldInfo? Find(Type type, string propertyName)
    {
        var fieldName = "_" + char.ToLowerInvariant(propertyName[0]) + propertyName[1..];
        for (var current = type; current is not null; current = current.BaseType)
        {
            var field = current.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (field is not null)
            {
                return field;
            }
        }
        return null;
    }
}
