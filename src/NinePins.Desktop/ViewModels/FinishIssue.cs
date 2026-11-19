using CommunityToolkit.Mvvm.Input;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// an entry of the check in the area "Finish": something missing (<paramref name="IsError"/>, prevents finishing,
/// Q61) or a warning that only has to be confirmed (Q65, Q90); a click shows the <paramref name="Area"/>
/// </summary>
public sealed record FinishIssue(ILocalizable Text, MatchReportArea Area, bool IsError)
{
    /// <summary>
    /// shows the area; on the entry, so the template needs no binding to the parent view
    /// </summary>
    public IRelayCommand<FinishIssue>? GoToCommand { get; init; }
}
