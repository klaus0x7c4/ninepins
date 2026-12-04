using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// the printed data of a player in one line, as in the line-up and the player selection
/// </summary>
public static class PlayerInfoText
{
    /// <summary>
    /// "Pass 4711 · 05/1990 · Men" and the optional <paramref name="detail"/>; the report prints the birth month
    /// and year (Q27)
    /// </summary>
    public static ILocalizable Create(string? passNumber, DateOnly birthDate, string? ageGroupName, string? detail = null)
    {
        var parts = new List<ILocalizable>
        {
            passNumber is null
                ? new Localized("MatchReportView.NoPassNumber")
                : new Localized("MatchReportView.PassNumber", passNumber),
            new Localized("MatchReportView.BirthMonth", birthDate),
        };
        if (ageGroupName is not null)
        {
            parts.Add(new NotLocalized(ageGroupName));
        }
        if (detail is not null)
        {
            parts.Add(new NotLocalized(detail));
        }
        return new LocalizedJoin(" · ", parts);
    }

    /// <summary>
    /// "[E]" or "[OE]" for a stand-in from another team of the club (Q31); null if none or unmarked (Q112)
    /// </summary>
    public static string? StandInTag(StandInMarker? marker) => marker switch
    {
        StandInMarker.FromOtherTeam => "[E]",
        StandInMarker.FromHigherTeam => "[OE]",
        _ => null,
    };

    /// <summary>
    /// the name with the stand-in marker, e.g. "Max Mustermann [E]"
    /// </summary>
    public static string NameWithStandInTag(MatchPlayer player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return StandInTag(player.StandIn) is { } tag ? $"{player.FullName} {tag}" : player.FullName;
    }
}
