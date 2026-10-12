using System.Reflection;
using FluentNHibernate;

namespace NinePins.NHib.Mapping;

/// <summary>
/// derives NOT NULL from the nullable annotations of the entities
/// </summary>
internal static class Nullability
{
    /// <returns>true if the property is a non-nullable value type or a non-nullable reference type</returns>
    public static bool IsRequired(Member member)
    {
        // NullabilityInfoContext is not thread-safe, hence a new one per call (only used while mapping)
        var info = new NullabilityInfoContext().Create((PropertyInfo)member.MemberInfo);
        return info.ReadState == NullabilityState.NotNull;
    }
}
