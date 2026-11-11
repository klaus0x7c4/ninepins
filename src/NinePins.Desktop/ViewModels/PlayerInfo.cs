using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a player who can get a playing right, e.g. "Mustermann, Max · KSV Musterstadt"
/// </summary>
/// <param name="Name">"Last name, First name"</param>
/// <param name="IsArchived">archived players are not offered for new playing rights (ADR-0015)</param>
public sealed record PlayerInfo(Guid Id, string Name, Guid ClubId, string ClubName, string? PassNumber, bool IsArchived = false) : IChoice
{
    private const string Separator = " · ";

    public ILocalizable Text => new NotLocalized($"{Name}{Separator}{ClubName}");
}
