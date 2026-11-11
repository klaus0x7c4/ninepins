using NinePins.Contracts;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a league a team can be registered in, e.g. "Landesklasse · 120 throws · 6 players"
/// </summary>
public sealed record LeagueInfo(
    Guid Id,
    Guid SeasonId,
    string Name,
    GameSystem GameSystem,
    int PlayersPerTeam,
    bool AllClubPlayersEligible) : IChoice
{
    private const string Separator = " · ";

    public ILocalizable Text => new LocalizedJoin(Separator, [new NotLocalized(Name), Details]);

    /// <summary>
    /// game system and players per team, e.g. "120 throws · 6 players"
    /// </summary>
    public ILocalizable Details => new LocalizedJoin(Separator,
    [
        new Localized($"{nameof(Contracts.GameSystem)}.{GameSystem}"),
        new LocalizedPlural("LeagueForm.PlayersPerTeamCount", PlayersPerTeam),
    ]);
}
