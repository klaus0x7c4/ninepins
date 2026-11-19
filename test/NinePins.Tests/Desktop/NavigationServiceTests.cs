using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class NavigationServiceTests
{
    private readonly NavigationService _navigation = new();

    [Fact]
    public void Start_Page_IsCurrentWithoutWayBack()
    {
        var page = new TestPage();

        _navigation.Start(page);

        Assert.Same(page, _navigation.CurrentPage);
        Assert.False(_navigation.CanGoBack);
        Assert.Equal(1, page.NavigatedToCount);
    }

    [Fact]
    public async Task Start_AfterNavigation_ForgetsHistory()
    {
        _navigation.Start(new TestPage());
        await _navigation.NavigateToAsync(new TestPage());

        _navigation.Start(new TestPage());

        Assert.False(_navigation.CanGoBack);
    }

    [Fact]
    public async Task NavigateToAsync_CurrentPageAllowsLeaving_ShowsPageAndCanGoBack()
    {
        var start = new TestPage();
        var next = new TestPage();
        _navigation.Start(start);

        var navigated = await _navigation.NavigateToAsync(next);

        Assert.True(navigated);
        Assert.Same(next, _navigation.CurrentPage);
        Assert.True(_navigation.CanGoBack);
        Assert.Equal(1, start.NavigatingFromCount);
        Assert.Equal(1, next.NavigatedToCount);
    }

    [Fact]
    public async Task ReplaceAsync_CurrentPageAllowsLeaving_GoingBackSkipsReplacedPage()
    {
        var start = new TestPage();
        var replaced = new TestPage();
        var next = new TestPage();
        _navigation.Start(start);
        await _navigation.NavigateToAsync(replaced);

        var navigated = await _navigation.ReplaceAsync(next);
        await _navigation.GoBackAsync();

        Assert.True(navigated);
        Assert.Equal(1, replaced.NavigatingFromCount);
        Assert.Equal(1, next.NavigatedToCount);
        Assert.Same(start, _navigation.CurrentPage);
        Assert.False(_navigation.CanGoBack);
    }

    [Fact]
    public async Task ReplaceAsync_CurrentPageCancels_StaysOnCurrentPage()
    {
        var start = new TestPage { CanLeave = false };
        _navigation.Start(start);

        var navigated = await _navigation.ReplaceAsync(new TestPage());

        Assert.False(navigated);
        Assert.Same(start, _navigation.CurrentPage);
    }

    [Fact]
    public async Task NavigateToAsync_CurrentPageCancels_StaysOnCurrentPage()
    {
        var start = new TestPage { CanLeave = false };
        _navigation.Start(start);

        var navigated = await _navigation.NavigateToAsync(new TestPage());

        Assert.False(navigated);
        Assert.Same(start, _navigation.CurrentPage);
        Assert.False(_navigation.CanGoBack);
    }

    [Fact]
    public async Task GoBackAsync_AfterNavigation_ShowsPreviousPageAgain()
    {
        var start = new TestPage();
        _navigation.Start(start);
        await _navigation.NavigateToAsync(new TestPage());

        var navigated = await _navigation.GoBackAsync();

        Assert.True(navigated);
        Assert.Same(start, _navigation.CurrentPage);
        Assert.False(_navigation.CanGoBack);
        Assert.Equal(2, start.NavigatedToCount);
    }

    [Fact]
    public async Task GoBackAsync_CurrentPageCancels_StaysOnCurrentPage()
    {
        _navigation.Start(new TestPage());
        var next = new TestPage { CanLeave = false };
        await _navigation.NavigateToAsync(next);

        var navigated = await _navigation.GoBackAsync();

        Assert.False(navigated);
        Assert.Same(next, _navigation.CurrentPage);
        Assert.True(_navigation.CanGoBack);
    }

    [Fact]
    public async Task GoBackAsync_NoPreviousPage_ReturnsFalseWithoutAskingPage()
    {
        var start = new TestPage();
        _navigation.Start(start);

        var navigated = await _navigation.GoBackAsync();

        Assert.False(navigated);
        Assert.Equal(0, start.NavigatingFromCount);
    }

    [Fact]
    public async Task NavigateToAsync_CanGoBackChanges_RaisesPropertyChanged()
    {
        _navigation.Start(new TestPage());
        var changed = new List<string?>();
        _navigation.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        await _navigation.NavigateToAsync(new TestPage());

        Assert.Contains(nameof(NavigationService.CurrentPage), changed);
        Assert.Contains(nameof(NavigationService.CanGoBack), changed);
    }

    private sealed class TestPage : PageViewModel
    {
        public bool CanLeave { get; init; } = true;

        public int NavigatedToCount { get; private set; }

        public int NavigatingFromCount { get; private set; }

        public override ILocalizable Title { get; } = new NotLocalized("Test");

        protected internal override void OnNavigatedTo() => NavigatedToCount++;

        protected internal override Task<bool> OnNavigatingFromAsync()
        {
            NavigatingFromCount++;
            return Task.FromResult(CanLeave);
        }
    }
}
