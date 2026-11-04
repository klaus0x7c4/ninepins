namespace NinePins.Contracts.MatchReports;

/// <summary>
/// marker of a stand-in player from another team of the club (*Ersatzspieler*, DKBC rules
/// "Dfbst 2.9.1"), selected by the user (Q31); the value is stored, so values are never renumbered
/// </summary>
public enum StandInMarker
{
    /// <summary><c>[E]</c>: from a lower or other team</summary>
    FromOtherTeam = 1,
    /// <summary><c>[OE]</c>: from a higher team</summary>
    FromHigherTeam = 2,
}
