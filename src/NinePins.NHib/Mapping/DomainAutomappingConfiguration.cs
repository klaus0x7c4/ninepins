using System.Reflection;
using FluentNHibernate;
using FluentNHibernate.Automapping;
using NinePins.Contracts;

namespace NinePins.NHib.Mapping;

/// <summary>
/// decides which types and members are mapped: all concrete entities, and their public properties that
/// have a setter (also a protected one) or a backing field
/// </summary>
/// <remarks>
/// computed properties (e.g. <see cref="Season.AgeReferenceDate"/>) have neither and are not mapped
/// </remarks>
internal sealed class DomainAutomappingConfiguration : DefaultAutomappingConfiguration
{
    public override bool ShouldMap(Type type)
    {
        return type.IsSubclassOf(typeof(Entity)) && !type.IsAbstract;
    }

    public override bool ShouldMap(Member member)
    {
        return member.IsProperty
            && member.IsPublic
            && (((PropertyInfo)member.MemberInfo).GetSetMethod(nonPublic: true) is not null
                || BackingField.Find(member.DeclaringType, member.Name) is not null);
    }

    public override bool AbstractClassIsLayerSupertype(Type type)
    {
        // their members are columns of the derived entities, they have no table of their own
        return type == typeof(Entity) || type == typeof(ArchivableEntity);
    }
}
