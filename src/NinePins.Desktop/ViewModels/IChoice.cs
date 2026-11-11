using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// text of an entry of a selection list, for the item templates of the views
/// </summary>
public interface IChoice
{
    ILocalizable Text { get; }
}
