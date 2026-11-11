using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

public class MainViewModelTests : DatabaseTestBase
{
    private readonly NavigationService _navigation = new();
    private readonly Localizer _localizer = new(NullLogger<LocalizerBase>.Instance);

    [Fact]
    public void Constructor_New_NoPageYet()
    {
        var viewModel = CreateViewModel();

        Assert.Null(viewModel.Navigation.CurrentPage);
    }

    [Fact]
    public void ShowFirstPage_NoVenue_SetupWithoutWayBack()
    {
        var viewModel = CreateViewModel(withVenue: false);

        viewModel.ShowFirstPage();

        Assert.IsType<SetupViewModel>(viewModel.Navigation.CurrentPage);
        Assert.False(viewModel.Navigation.CanGoBack);
    }

    [Fact]
    public void ShowFirstPage_VenueStored_StartPageWithoutWayBack()
    {
        var viewModel = CreateViewModel();

        viewModel.ShowFirstPage();

        Assert.IsType<StartViewModel>(viewModel.Navigation.CurrentPage);
        Assert.False(viewModel.Navigation.CanGoBack);
    }

    [Fact]
    public async Task GoBackCommand_AfterNavigation_ReturnsToStartPage()
    {
        var viewModel = CreateViewModel();
        viewModel.ShowFirstPage();
        var start = viewModel.Navigation.CurrentPage;
        await _navigation.NavigateToAsync(TestPages.CreateMasterData(Database));

        await viewModel.GoBackCommand.ExecuteAsync(null);

        Assert.Same(start, viewModel.Navigation.CurrentPage);
    }

    [Fact]
    public async Task OpenAboutCommand_OnStartPage_OpensAboutPageWithWayBack()
    {
        var viewModel = CreateViewModel();
        viewModel.ShowFirstPage();

        await viewModel.OpenAboutCommand.ExecuteAsync(null);

        Assert.IsType<AboutViewModel>(viewModel.Navigation.CurrentPage);
        Assert.True(viewModel.Navigation.CanGoBack);
    }

    [Fact]
    public async Task OpenAboutCommand_AboutPageShown_StaysOnSamePage()
    {
        var viewModel = CreateViewModel();
        viewModel.ShowFirstPage();
        await viewModel.OpenAboutCommand.ExecuteAsync(null);
        var about = viewModel.Navigation.CurrentPage;

        await viewModel.OpenAboutCommand.ExecuteAsync(null);

        Assert.Same(about, viewModel.Navigation.CurrentPage);
        await viewModel.GoBackCommand.ExecuteAsync(null);
        Assert.IsType<StartViewModel>(viewModel.Navigation.CurrentPage);
    }

    [Fact]
    public async Task CanCloseAsync_PageWithoutChanges_True()
    {
        var viewModel = CreateViewModel();
        viewModel.ShowFirstPage();

        Assert.True(await viewModel.CanCloseAsync());
    }

    [Fact]
    public async Task CanCloseAsync_SecondRequestWhilePageAsks_FalseWithoutAskingAgain()
    {
        var viewModel = CreateViewModel();
        var page = new AskingPage();
        _navigation.Start(page);

        var first = viewModel.CanCloseAsync();
        var second = await viewModel.CanCloseAsync();
        page.Answer.SetResult(true);

        Assert.False(second);
        Assert.True(await first);
        Assert.Equal(1, page.AskedCount);
    }

    [Fact]
    public async Task CanCloseAsync_AfterAnsweredRequest_AsksAgain()
    {
        var viewModel = CreateViewModel();
        var page = new AskingPage();
        page.Answer.SetResult(false);
        _navigation.Start(page);

        Assert.False(await viewModel.CanCloseAsync());
        Assert.False(await viewModel.CanCloseAsync());
        Assert.Equal(2, page.AskedCount);
    }

    /// <param name="withVenue">stores a venue, so the start page is the first page</param>
    private MainViewModel CreateViewModel(bool withVenue = true)
    {
        if (withVenue)
        {
            Save(new Venue("Kegelbahn am Markt", "Eichberg"));
        }

        return new MainViewModel(
            _navigation,
            new DialogService(new FakeClipboard(), new NoopLocalizer()),
            _localizer,
            TestPages.Version,
            Database,
            () => new StartViewModel(Database, _navigation, () => TestPages.CreateMasterData(Database), () => TestPages.CreateSettings(_navigation, Database)),
            () => TestPages.CreateSetup(_navigation, Database),
            () => TestPages.CreateAbout(_navigation));
    }

    /// <summary>
    /// a page that asks the user before it is left; the test gives the answer
    /// </summary>
    private sealed class AskingPage : PageViewModel
    {
        public TaskCompletionSource<bool> Answer { get; } = new();

        public int AskedCount { get; private set; }

        public override ILocalizable Title { get; } = new NotLocalized("Test");

        protected internal override Task<bool> OnNavigatingFromAsync()
        {
            AskedCount++;
            return Answer.Task;
        }
    }
}
