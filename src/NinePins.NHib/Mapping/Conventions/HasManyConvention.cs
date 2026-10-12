using System.Reflection;
using FluentNHibernate.Conventions;
using FluentNHibernate.Conventions.Inspections;
using FluentNHibernate.Conventions.Instances;

namespace NinePins.NHib.Mapping.Conventions;

/// <summary>
/// one-to-many collections are owned by the parent (e.g. <see cref="Contracts.Team.Registrations"/>):
/// accessed through the backing field (the property is read-only), saved and deleted with the parent,
/// removed elements are deleted. The reference of the child to the parent maintains the relation
/// (inverse).
/// </summary>
internal sealed class HasManyConvention : IHasManyConvention
{
    public void Apply(IOneToManyCollectionInstance instance)
    {
        instance.Access.CamelCaseField(CamelCasePrefix.Underscore);
        instance.AsBag();
        instance.Inverse();
        instance.Cascade.AllDeleteOrphan();
        instance.Key.Column(GetParentReference(instance.ChildType, instance.EntityType).Name + "Id");
    }

    /// <summary>
    /// the property of the child referencing the parent, e.g. <see cref="Contracts.PlayingRight.Registration"/>;
    /// its column is the key of the collection
    /// </summary>
    private static PropertyInfo GetParentReference(Type childType, Type parentType)
    {
        var references = childType.GetProperties().Where(p => p.PropertyType == parentType).ToList();
        if (references.Count != 1)
        {
            throw new InvalidOperationException(
                $"{childType.Name} needs exactly one property referencing {parentType.Name} to map the collection of {parentType.Name}");
        }
        return references[0];
    }
}
