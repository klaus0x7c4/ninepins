using FluentNHibernate.Automapping;
using FluentNHibernate.Automapping.Alterations;
using NinePins.Contracts;

namespace NinePins.NHib.Mapping.Overrides;

internal sealed class ClubOverride : IAutoMappingOverride<Club>
{
    public void Override(AutoMapping<Club> mapping)
    {
        // the logo belongs to the club: saved and deleted with it; a replaced or removed logo is deleted
        // by a trigger (DeleteReplacedImages)
        mapping.References(x => x.Logo).Cascade.All();
    }
}
