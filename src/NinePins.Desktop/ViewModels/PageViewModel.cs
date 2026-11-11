using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a page shown in the main window (start page, master data, settings, …); pages replace each other
/// through the <see cref="Navigation.NavigationService"/> (ADR-0016)
/// </summary>
public abstract class PageViewModel : ViewModelBase
{
    /// <summary>
    /// title in the header bar
    /// </summary>
    public abstract ILocalizable Title { get; }

    /// <summary>
    /// shown after the title, e.g. the selected master data category; null if there is none
    /// </summary>
    public virtual ILocalizable? Subtitle => null;

    /// <summary>
    /// whether the header bar offers the language selection (start page, first-time setup)
    /// </summary>
    public virtual bool ShowsLanguageSelection => false;

    /// <summary>
    /// called when the page becomes the current page, also when the user returns to it
    /// </summary>
    protected internal virtual void OnNavigatedTo()
    {
    }

    /// <summary>
    /// called before the page is left; a page with changes saves them here or cancels the navigation
    /// (automatic save, ADR-0016)
    /// </summary>
    /// <returns>false to stay on the page</returns>
    protected internal virtual Task<bool> OnNavigatingFromAsync() => Task.FromResult(true);
}
