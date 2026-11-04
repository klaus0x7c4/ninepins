namespace NinePins.Contracts.MatchReports;

/// <summary>
/// warning on an unusual value of a match report, found by <see cref="MatchReportWarnings.Find"/>
/// </summary>
/// <remarks>equal if all values and the arguments (in order) are equal</remarks>
/// <param name="Code">kind of warning, localized by the UI</param>
/// <param name="Side">team concerned, null for the whole report</param>
/// <param name="Position">position number concerned (1-based), null if not position-specific</param>
/// <param name="Role">player or substitute concerned, null if not player-specific</param>
/// <param name="Lane">lane number concerned (1-based), null if not lane-specific</param>
/// <param name="Arguments">format arguments of the localized text, documented at the <see cref="WarningCode"/> values</param>
public sealed record MatchReportWarning(
    WarningCode Code, MatchSide? Side, int? Position, LineUpRole? Role, int? Lane, IReadOnlyList<object> Arguments)
{
    public static MatchReportWarning ForReport(WarningCode code, params object[] arguments)
    {
        return new(code, null, null, null, null, arguments);
    }

    public bool Equals(MatchReportWarning? other)
    {
        return other is not null
            && Code == other.Code
            && Side == other.Side
            && Position == other.Position
            && Role == other.Role
            && Lane == other.Lane
            && Arguments.SequenceEqual(other.Arguments);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Code);
        hash.Add(Side);
        hash.Add(Position);
        hash.Add(Role);
        hash.Add(Lane);
        foreach (var argument in Arguments)
        {
            hash.Add(argument);
        }
        return hash.ToHashCode();
    }
}
