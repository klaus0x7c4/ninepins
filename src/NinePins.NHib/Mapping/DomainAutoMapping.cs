using FluentNHibernate.Automapping;
using NinePins.Contracts;
using NinePins.NHib.Mapping.Conventions;
using NinePins.NHib.Mapping.Overrides;

namespace NinePins.NHib.Mapping;

/// <summary>
/// auto mapping of all entities of the domain model with the conventions and overrides of this
/// namespace (ADR-0004)
/// </summary>
/// <remarks>
/// conventions and overrides are registered explicitly: FluentNHibernate's assembly scanning only finds
/// public types, and they are internal
/// </remarks>
internal static class DomainAutoMapping
{
    public static AutoPersistenceModel Create()
    {
        return AutoMap.AssemblyOf<Entity>(new DomainAutomappingConfiguration())
            .Conventions.Add(
                new IdConvention(),
                new VersionConvention(),
                new PropertyConvention(),
                new ReferenceConvention(),
                new HasManyConvention())
            .Override<Club>(new ClubOverride().Override)
            .Override<Image>(new ImageOverride().Override)
            .Override<Player>(new PlayerOverride().Override);
    }
}
