using FluentNHibernate.Automapping;
using FluentNHibernate.Automapping.Alterations;
using NinePins.Contracts;

namespace NinePins.NHib.Mapping.Overrides;

internal sealed class PlayerOverride : IAutoMappingOverride<Player>
{
    public void Override(AutoMapping<Player> mapping)
    {
        // the photo belongs to the player: saved and deleted with it; a replaced or removed photo is
        // deleted by a trigger (DeleteReplacedImages)
        mapping.References(x => x.Photo).Cascade.All();
    }
}
