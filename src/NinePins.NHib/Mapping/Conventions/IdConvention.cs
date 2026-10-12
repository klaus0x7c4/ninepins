using FluentNHibernate.Conventions;
using FluentNHibernate.Conventions.Instances;

namespace NinePins.NHib.Mapping.Conventions;

/// <summary>
/// the id is assigned on creation by <see cref="Contracts.Entity"/> (GUID v7, ADR-0012)
/// </summary>
internal sealed class IdConvention : IIdConvention
{
    public void Apply(IIdentityInstance instance)
    {
        instance.Column("Id");
        instance.GeneratedBy.Assigned();
    }
}
