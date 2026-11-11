using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a team registered in the league of the league form (Q73); its playing rights are edited at the team
/// </summary>
/// <param name="PlayingRightCount">the players with a playing right in this registration</param>
public sealed record RegisteredTeamRow(LeagueTeamInfo Team, int PlayingRightCount)
{
    /// <summary>
    /// e.g. "5 eligible players"
    /// </summary>
    public ILocalizable PlayingRightsText => new LocalizedPlural("LeagueForm.PlayingRightCount", PlayingRightCount);
}
