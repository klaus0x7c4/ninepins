using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// entry of the season filter of the list of match reports: one season, or all seasons
/// </summary>
/// <param name="SeasonId">null: all seasons</param>
public sealed record SeasonFilter(Guid? SeasonId, ILocalizable Text) : IChoice
{
    public static SeasonFilter AllSeasons { get; } = new(null, new Localized("MatchReportsView.AllSeasons"));

    public static SeasonFilter For(Guid seasonId, string seasonName) =>
        new(seasonId, new Localized("MatchReportsView.Season", seasonName));
}
