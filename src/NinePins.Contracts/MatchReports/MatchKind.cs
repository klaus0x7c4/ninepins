namespace NinePins.Contracts.MatchReports;

/// <summary>
/// type of a match (*Spielart*, property <see cref="MatchReport.MatchType"/>; not named MatchType because of
/// System.IO.MatchType in the implicit usings); the value is stored, so values are never renumbered
/// </summary>
public enum MatchKind
{
    LeagueMatch = 1,
    CupMatch = 2,
    InternationalMatch = 3,
    ClubMatch = 4,
}
