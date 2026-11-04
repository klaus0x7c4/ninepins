namespace NinePins.Contracts.MatchReports;

/// <summary>
/// lifecycle of a match report; the value is stored, so values are never renumbered
/// </summary>
public enum MatchReportState
{
    InProgress = 1,
    /// <summary>finished; can be reopened (Q14)</summary>
    Finished = 2,
}
