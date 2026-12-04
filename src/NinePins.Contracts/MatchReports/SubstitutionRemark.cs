namespace NinePins.Contracts.MatchReports;

/// <summary>
/// the usual remark of a substitution, "B für A ab Wurf N." (Q88) or "B für A in der Einspielzeit." (Q109); German like the default checklist, as the
/// report language is always German for now (Q41). The throw number is not stored otherwise (Q58).
/// </summary>
public static class SubstitutionRemark
{
    /// <param name="substituteName">the player coming in</param>
    /// <param name="replacedName">the player who is replaced</param>
    /// <param name="fromThrow">first throw of the substitute</param>
    public static string Format(string substituteName, string replacedName, int fromThrow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(substituteName);
        ArgumentException.ThrowIfNullOrWhiteSpace(replacedName);

        return $"{substituteName} für {replacedName} ab Wurf {fromThrow}.";
    }

    /// <summary>
    /// a substitution during the warm-up, which counts like any other substitution (Q109)
    /// </summary>
    /// <param name="substituteName">the player coming in</param>
    /// <param name="replacedName">the player who is replaced</param>
    public static string FormatWarmUp(string substituteName, string replacedName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(substituteName);
        ArgumentException.ThrowIfNullOrWhiteSpace(replacedName);

        return $"{substituteName} für {replacedName} in der Einspielzeit.";
    }

    /// <summary>
    /// <paramref name="remarks"/> with <paramref name="line"/> as a new last line
    /// </summary>
    public static string AppendTo(string? remarks, string line)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(line);

        return string.IsNullOrWhiteSpace(remarks) ? line : $"{remarks.TrimEnd()}\n{line}";
    }
}
