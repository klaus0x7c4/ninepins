using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a team in the league form: to choose for a registration and in the list of the registered teams
/// </summary>
/// <param name="IsArchived">archived teams are not offered for a new registration, existing ones stay</param>
public sealed record LeagueTeamInfo(Guid Id, string Name, string ClubName, bool IsArchived = false) : IChoice
{
    private const string Separator = " · ";

    /// <summary>
    /// e.g. "KSV Musterstadt II · KSV Musterstadt"
    /// </summary>
    public ILocalizable Text => new NotLocalized($"{Name}{Separator}{ClubName}");
}
