using CommunityToolkit.Mvvm.ComponentModel;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// an item of the checklist in the association form
/// </summary>
public sealed partial class ChecklistItemRow : ViewModelBase
{
    /// <param name="id">id of the stored item; null for a new item</param>
    public ChecklistItemRow(Guid? id, string? text)
    {
        Id = id;
        Text = text;
    }

    public Guid? Id { get; set; }

    [ObservableProperty]
    public partial string? Text { get; set; }

    /// <summary>
    /// position shown in front of the item, 1-based
    /// </summary>
    [ObservableProperty]
    public partial int Number { get; set; }

    [ObservableProperty]
    public partial ILocalizable? TextError { get; set; }

    partial void OnTextChanged(string? value) => TextError = null;
}
