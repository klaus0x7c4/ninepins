namespace NinePins.Contracts.MatchReports;

/// <summary>
/// unusual value of a match report; only a hint, the report can still be finished (Q56, Q65)
/// </summary>
/// <remarks>
/// the UI shows the localized text of the resource key 'WarningCode.&lt;Value&gt;', formatted with
/// <see cref="MatchReportWarning.Arguments"/>. Values are never renumbered.
/// </remarks>
public enum WarningCode
{
    /// <summary>low total pins on a lane; argument: limit</summary>
    TotalPinsLow = 1,
    /// <summary>high total pins on a lane; argument: limit</summary>
    TotalPinsHigh = 2,
    /// <summary>high full pins on a lane; argument: limit</summary>
    FullPinsHigh = 3,
    /// <summary>high clearing pins on a lane; argument: limit</summary>
    ClearingPinsHigh = 4,
    /// <summary>many misses on a lane; argument: limit</summary>
    MissesHigh = 5,
    /// <summary>the match date is in the future</summary>
    MatchDateInFuture = 6,
    /// <summary>the match date is outside the season of the league; arguments: start and end of the season</summary>
    MatchDateOutsideSeason = 7,
    /// <summary>the lane certification has expired on the match date; argument: expiry date</summary>
    LaneCertificationExpired = 8,
    /// <summary>more substitutions than allowed for the team; argument: allowed substitutions</summary>
    TooManySubstitutions = 9,
    /// <summary>the player has no playing right for the team in the season of the league (Q59); argument: name
    /// of the player</summary>
    PlayingRightMissing = 10,
    /// <summary>the match took less time than the pure playing time; argument: estimated playing time in minutes</summary>
    MatchDurationTooShort = 11,
    /// <summary>the match took much longer than estimated; argument: estimated playing time in minutes</summary>
    MatchDurationTooLong = 12,
    /// <summary>the end time is not after the start time, so the match ended on the next day (Q67);
    /// usually a typo, except e.g. for 24-hour bowling</summary>
    MatchEndsNextDay = 13,
    /// <summary>rounds of a Sudden Victory are entered, but the match is no draw decided by a Sudden Victory (any more),
    /// e.g. after a lane result was corrected; they can be removed</summary>
    SuddenVictoryNotNeeded = 14,
    /// <summary>a round of the Sudden Victory has more pins than a team can score, e.g. after the lane count was lowered;
    /// argument: the most pins (<see cref="MatchReport.MaxSuddenVictoryRoundPins"/>)</summary>
    SuddenVictoryPinsTooHigh = 15,
}
