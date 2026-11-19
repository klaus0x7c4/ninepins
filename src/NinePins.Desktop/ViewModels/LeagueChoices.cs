using System.Globalization;
using NHibernate;
using NHibernate.Linq;
using NinePins.Contracts;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// the leagues and teams offered for a match report, in the new report and in the area "Game"
/// </summary>
internal static class LeagueChoices
{
    /// <summary>
    /// order of league and team names
    /// </summary>
    public static StringComparer ByName => StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);

    /// <summary>
    /// the league with its association, e.g. "Landesklasse (TKV)"
    /// </summary>
    public static EntityChoice Create(Guid id, string leagueName, string associationName) =>
        new(id, $"{leagueName} ({associationName})");

    /// <summary>
    /// the teams registered in the leagues of the season, without the archived ones, by league and sorted by name
    /// and club
    /// </summary>
    /// <param name="seasonId">null: no team</param>
    public static ILookup<Guid, LeagueTeamInfo> LoadTeams(ISession session, Guid? seasonId)
    {
        ArgumentNullException.ThrowIfNull(session);

        var byName = ByName;
        return session.Query<TeamRegistration>()
            .Where(registration => registration.League.Season.Id == seasonId)
            .Select(registration => new
            {
                LeagueId = registration.League.Id,
                TeamId = registration.Team.Id,
                TeamName = registration.Team.Name,
                ClubName = registration.Team.Club.Name,
                registration.Team.ArchivedAt,
            })
            .ToList()
            .Where(registration => registration.ArchivedAt is null)
            .OrderBy(registration => registration.TeamName, byName)
            .ThenBy(registration => registration.ClubName, byName)
            .ToLookup(
                registration => registration.LeagueId,
                registration => new LeagueTeamInfo(registration.TeamId, registration.TeamName, registration.ClubName));
    }
}
