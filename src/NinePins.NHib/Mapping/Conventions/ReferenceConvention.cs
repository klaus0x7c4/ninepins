using FluentNHibernate.Conventions;
using FluentNHibernate.Conventions.Inspections;
using FluentNHibernate.Conventions.Instances;

namespace NinePins.NHib.Mapping.Conventions;

/// <summary>
/// many-to-one references: foreign key column <c>&lt;Property&gt;Id</c>, field access if there is a
/// backing field, not null unless the property is nullable; loaded lazily (proxy) as by default
/// </summary>
internal sealed class ReferenceConvention : IReferenceConvention
{
    public void Apply(IManyToOneInstance instance)
    {
        instance.Column(instance.Name + "Id");

        if (BackingField.Find(instance.EntityType, instance.Name) is not null)
        {
            instance.Access.CamelCaseField(CamelCasePrefix.Underscore);
        }

        if (Nullability.IsRequired(instance.Property))
        {
            instance.Not.Nullable();
        }
        else
        {
            instance.Nullable();
        }
    }
}
