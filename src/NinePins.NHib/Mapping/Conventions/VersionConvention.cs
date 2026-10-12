using FluentNHibernate.Conventions;
using FluentNHibernate.Conventions.Instances;

namespace NinePins.NHib.Mapping.Conventions;

/// <summary>
/// <see cref="Contracts.Entity.Version"/> is 0 for new entities, so NHibernate recognizes them without
/// a database round trip despite the assigned id; updates use it for optimistic concurrency (ADR-0012)
/// </summary>
internal sealed class VersionConvention : IVersionConvention
{
    public void Apply(IVersionInstance instance)
    {
        instance.Column("Version");
        instance.UnsavedValue("0");
    }
}
