using NinePins.Contracts.MatchReports;

namespace NinePins.Contracts;

/// <summary>
/// league created by the first-time setup, so friendly matches can be reported right away: German name like
/// the default checklist (Q76), mixed, 120 throws with 6 players, every club player eligible (Q82), club match
/// (Q86); users can change it like any other league
/// </summary>
public static class DefaultLeague
{
    public const string FriendlyMatchName = "Freundschaftsspiel";
    public const LeagueCategory FriendlyMatchCategory = LeagueCategory.Mixed;
    public const GameSystem FriendlyMatchGameSystem = GameSystem.Throws120;
    public const int FriendlyMatchPlayersPerTeam = 6;
    public const MatchKind FriendlyMatchMatchType = MatchKind.ClubMatch;

    public static League CreateFriendlyMatch(Season season, Association association)
    {
        return new League(FriendlyMatchName, season, association, FriendlyMatchCategory, FriendlyMatchGameSystem, FriendlyMatchPlayersPerTeam)
        {
            AllClubPlayersEligible = true,
            MatchType = FriendlyMatchMatchType,
        };
    }
}
