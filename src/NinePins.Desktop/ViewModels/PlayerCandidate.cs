using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// group of a player in the player selection (ADR-0020)
/// </summary>
public enum PlayerCandidateGroup
{
    /// <summary>with a playing right in the league, or of the team's club if all club players are eligible</summary>
    Eligible = 1,

    /// <summary>of the team's club without a playing right: a stand-in [E] / [OE] from another team (Q31)</summary>
    StandIn = 2,

    /// <summary>of another club without a playing right; shown after a search, gives a warning (Q59)</summary>
    Other = 3,
}

/// <summary>
/// a player offered by the player selection
/// </summary>
/// <param name="Detail">e.g. the club of a player of another club or the teams of a stand-in; null if none</param>
/// <param name="UsedAt">where the player is already in the line-up of the report; null if not</param>
public sealed record PlayerCandidate(
    Guid Id,
    string FirstName,
    string LastName,
    string? PassNumber,
    DateOnly BirthDate,
    string? AgeGroupName,
    PlayerCandidateGroup Group,
    string? Detail,
    ILocalizable? UsedAt)
{
    public string FullName => $"{FirstName} {LastName}";

    /// <summary>
    /// e.g. "Pass 4711 · 05/1990 · Men · SG Eichberg"
    /// </summary>
    public ILocalizable Info => PlayerInfoText.Create(PassNumber, BirthDate, AgeGroupName, Detail);

    public bool IsUsed => UsedAt is not null;

    public bool IsAvailable => UsedAt is null;
}
