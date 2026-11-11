using System.Globalization;
using NHibernate;
using NHibernate.Linq;
using NinePins.Contracts;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// the clubs offered in a form, e.g. for a player or a team
/// </summary>
public static class ClubChoices
{
    /// <summary>
    /// the active clubs sorted by name; archived clubs are not offered (ADR-0015), except
    /// <paramref name="shownClubId"/>
    /// </summary>
    /// <param name="shownClubId">the club of the shown entry, offered even if it is archived</param>
    public static IReadOnlyList<EntityChoice> Load(ISession session, Guid? shownClubId)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session.Query<Club>()
            .Select(club => new { club.Id, club.Name, club.ArchivedAt })
            .ToList()
            .Where(club => club.ArchivedAt is null || club.Id == shownClubId)
            .OrderBy(club => club.Name, StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true))
            .Select(club => new EntityChoice(club.Id, club.Name))
            .ToList();
    }
}
