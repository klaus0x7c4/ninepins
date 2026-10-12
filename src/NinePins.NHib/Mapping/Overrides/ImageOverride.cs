using FluentNHibernate.Automapping;
using FluentNHibernate.Automapping.Alterations;
using FluentNHibernate.Mapping;
using NinePins.Contracts;

namespace NinePins.NHib.Mapping.Overrides;

internal sealed class ImageOverride : IAutoMappingOverride<Image>
{
    public void Override(AutoMapping<Image> mapping)
    {
        // the property exposes the bytes read-only; NHibernate reads and writes the byte[] field
        mapping.Map(x => x.Content)
            .Access.CamelCaseField(Prefix.Underscore)
            .CustomType("BinaryBlob")
            .Length(int.MaxValue)
            .Not.Nullable();
    }
}
