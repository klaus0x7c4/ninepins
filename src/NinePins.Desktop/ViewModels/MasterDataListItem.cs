namespace NinePins.Desktop.ViewModels;

/// <summary>
/// an entry in the list of a master data category, e.g. "Thüringer Keglerverband e.V." / "TKV"
/// </summary>
/// <param name="IsArchived">the entry is archived (ADR-0015): hidden unless *Show archived* is on, marked
/// in the list</param>
public sealed record MasterDataListItem(Guid Id, string Title, string? Subtitle, bool IsArchived = false)
{
    /// <summary>
    /// stands for the new entry in the form until it is created: on top of the list, titled with the heading of
    /// the form
    /// </summary>
    public static MasterDataListItem NewEntry { get; } = new(Guid.Empty, string.Empty, null) { IsNew = true };

    public bool IsNew { get; private init; }
}
