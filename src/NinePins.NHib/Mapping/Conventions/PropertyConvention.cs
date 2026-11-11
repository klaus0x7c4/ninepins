using FluentNHibernate.Conventions;
using FluentNHibernate.Conventions.Inspections;
using FluentNHibernate.Conventions.Instances;

namespace NinePins.NHib.Mapping.Conventions;

/// <summary>
/// columns of simple properties:
/// <list type="bullet">
/// <item>properties with a backing field are accessed through the field, so loading does not run the
/// validation of the setter (ADR-0011)</item>
/// <item>enums are stored as integer; their values are never renumbered</item>
/// <item>times are UTC (<see cref="UtcDateTimeTextType"/>)</item>
/// <item>string lengths come from the limits of the entity (<see cref="MaxLength"/>)</item>
/// <item>not null unless the property is nullable</item>
/// </list>
/// </summary>
internal sealed class PropertyConvention : IPropertyConvention
{
    public void Apply(IPropertyInstance instance)
    {
        if (BackingField.Find(instance.EntityType, instance.Name) is not null)
        {
            instance.Access.CamelCaseField(CamelCasePrefix.Underscore);
        }

        var type = instance.Property.PropertyType;
        var underlyingType = Nullable.GetUnderlyingType(type) ?? type;
        if (underlyingType.IsEnum)
        {
            instance.CustomType(underlyingType);
        }
        else if (underlyingType == typeof(DateTime))
        {
            instance.CustomType<UtcDateTimeTextType>();
        }
        else if (type == typeof(string))
        {
            instance.Length(MaxLength.Of(instance.EntityType, instance.Name));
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
