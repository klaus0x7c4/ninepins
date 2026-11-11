using CommunityToolkit.Mvvm.ComponentModel;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a player with a playing right in a registration of the team form
/// </summary>
public sealed partial class PlayingRightRow : ObservableObject
{
    public PlayingRightRow(PlayerInfo player, bool isGuest)
    {
        ArgumentNullException.ThrowIfNull(player);

        Player = player;
        IsGuest = isGuest;
    }

    public PlayerInfo Player { get; }

    /// <summary>
    /// a player of another club (guest playing permit)
    /// </summary>
    [ObservableProperty]
    public partial bool IsGuest { get; set; }
}
