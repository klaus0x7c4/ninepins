using CommunityToolkit.Mvvm.ComponentModel;
using NinePins.Desktop.ViewModels;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// navigation inside the main window (ADR-0016): keeps the current page and the pages to go back to
/// </summary>
public sealed partial class NavigationService : ObservableObject
{
    private readonly Stack<PageViewModel> _history = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanGoBack))]
    public partial PageViewModel? CurrentPage { get; private set; }

    public bool CanGoBack => _history.Count > 0;

    /// <summary>
    /// shows <paramref name="page"/> as the first page without a way back, e.g. the start page after
    /// the app start; the current page is not asked
    /// </summary>
    public void Start(PageViewModel page)
    {
        ArgumentNullException.ThrowIfNull(page);

        _history.Clear();
        Show(page);
    }

    /// <summary>
    /// shows <paramref name="page"/>; the current page can be returned to with <see cref="GoBackAsync"/>
    /// </summary>
    /// <returns>false if the current page cancelled the navigation</returns>
    public async Task<bool> NavigateToAsync(PageViewModel page)
    {
        ArgumentNullException.ThrowIfNull(page);

        if (!await CanLeaveCurrentPageAsync())
        {
            return false;
        }

        if (CurrentPage is not null)
        {
            _history.Push(CurrentPage);
        }
        Show(page);
        return true;
    }

    /// <summary>
    /// shows <paramref name="page"/> instead of the current page: going back skips the current page, e.g.
    /// from a new match report to the start page instead of the form it was created with
    /// </summary>
    /// <returns>false if the current page cancelled the navigation</returns>
    public async Task<bool> ReplaceAsync(PageViewModel page)
    {
        ArgumentNullException.ThrowIfNull(page);

        if (!await CanLeaveCurrentPageAsync())
        {
            return false;
        }

        Show(page);
        return true;
    }

    /// <summary>
    /// returns to the previous page
    /// </summary>
    /// <returns>false if there is no previous page or the current page cancelled the navigation</returns>
    public async Task<bool> GoBackAsync()
    {
        if (!CanGoBack || !await CanLeaveCurrentPageAsync())
        {
            return false;
        }

        Show(_history.Pop());
        return true;
    }

    /// <summary>
    /// asks the current page whether it may be left (it saves its changes or asks the user), e.g.
    /// before the window is closed
    /// </summary>
    public Task<bool> CanLeaveCurrentPageAsync()
    {
        return CurrentPage?.OnNavigatingFromAsync() ?? Task.FromResult(true);
    }

    private void Show(PageViewModel page)
    {
        CurrentPage = page;
        page.OnNavigatedTo();
    }
}
