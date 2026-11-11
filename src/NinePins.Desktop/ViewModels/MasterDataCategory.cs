namespace NinePins.Desktop.ViewModels;

/// <summary>
/// area of the master data page, selected in the navigation rail (ADR-0016)
/// </summary>
public enum MasterDataCategory
{
    Players = 1,
    Teams = 2,
    Clubs = 3,
    Leagues = 4,
    Seasons = 5,
    Associations = 6,
    AgeGroups = 7,
}

/// <summary>
/// group of categories in the navigation rail
/// </summary>
public enum MasterDataGroup
{
    PeopleAndTeams = 1,
    Competition = 2,
    Rules = 3,
}

/// <summary>
/// entry of the navigation rail
/// </summary>
/// <param name="StartsGroup">the first entry of its group shows the group label</param>
public sealed record MasterDataCategoryItem(MasterDataCategory Category, MasterDataGroup Group, bool StartsGroup)
{
    /// <summary>
    /// all categories in the order of the navigation rail
    /// </summary>
    public static IReadOnlyList<MasterDataCategoryItem> All { get; } = Create(
        (MasterDataCategory.Players, MasterDataGroup.PeopleAndTeams),
        (MasterDataCategory.Teams, MasterDataGroup.PeopleAndTeams),
        (MasterDataCategory.Clubs, MasterDataGroup.PeopleAndTeams),
        (MasterDataCategory.Leagues, MasterDataGroup.Competition),
        (MasterDataCategory.Seasons, MasterDataGroup.Competition),
        (MasterDataCategory.Associations, MasterDataGroup.Rules),
        (MasterDataCategory.AgeGroups, MasterDataGroup.Rules));

    private static MasterDataCategoryItem[] Create(params (MasterDataCategory Category, MasterDataGroup Group)[] entries)
    {
        return [.. entries.Select((entry, i) =>
            new MasterDataCategoryItem(entry.Category, entry.Group, i == 0 || entries[i - 1].Group != entry.Group))];
    }
}
