using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

public class StartViewModelTests : DatabaseTestBase
{
    private readonly NavigationService _navigation = new();
    private readonly NoopLocalizer _localizer = new();

    [Fact]
    public void OnNavigatedTo_NoVenue_VenueNameNull()
    {
        var page = CreatePage();

        _navigation.Start(page);

        Assert.Null(page.VenueName);
        Assert.Null(page.VenueDetails);
    }

    [Fact]
    public void OnNavigatedTo_VenueWithAllDetails_ShowsNameAndDetails()
    {
        var venue = new Venue("Kegelsportzentrum Lindental", "Lindental")
        {
            LaneCount = 4,
            LaneSurface = LaneSurface.Segment,
            LaneCertificationValidUntil = new DateOnly(2027, 3, 31),
        };
        Save(venue);
        var page = CreatePage();

        _navigation.Start(page);

        Assert.Equal("Kegelsportzentrum Lindental", page.VenueName);
        // the NoopLocalizer shows keys and arguments instead of texts
        Assert.Equal(
            "Lindental · StartView.LaneCount(4) · LaneSurface.Segment · StartView.LaneCertificationValidUntil(31.03.2027)",
            page.VenueDetails?.Get(new FixedFormatLocalizer()));
    }

    [Fact]
    public void OnNavigatedTo_VenueWithoutOptionalDetails_ShowsTownOnly()
    {
        Save(new Venue("Kegelbahn am Markt", "Eichberg"));
        var page = CreatePage();

        _navigation.Start(page);

        Assert.Equal("Eichberg", page.VenueDetails?.Get(_localizer));
    }

    [Fact]
    public async Task OnNavigatedTo_ReturnToStartPage_ReloadsVenue()
    {
        var page = CreatePage();
        _navigation.Start(page);
        await _navigation.NavigateToAsync(TestPages.CreateSettings(_navigation, Database));
        Save(new Venue("Kegelbahn am Markt", "Eichberg"));

        await _navigation.GoBackAsync();

        Assert.Equal("Kegelbahn am Markt", page.VenueName);
    }

    [Fact]
    public async Task NewMatchReportCommand_Execute_NavigatesToNewMatchReport()
    {
        var page = CreatePage();
        _navigation.Start(page);

        await page.NewMatchReportCommand.ExecuteAsync(null);

        Assert.IsType<NewMatchReportViewModel>(_navigation.CurrentPage);
        Assert.True(_navigation.CanGoBack);
    }

    [Fact]
    public async Task OpenMasterDataCommand_Execute_NavigatesToMasterData()
    {
        var page = CreatePage();
        _navigation.Start(page);

        await page.OpenMasterDataCommand.ExecuteAsync(null);

        Assert.IsType<MasterDataViewModel>(_navigation.CurrentPage);
        Assert.True(_navigation.CanGoBack);
    }

    [Fact]
    public async Task OpenSettingsCommand_Execute_NavigatesToSettings()
    {
        var page = CreatePage();
        _navigation.Start(page);

        await page.OpenSettingsCommand.ExecuteAsync(null);

        Assert.IsType<SettingsViewModel>(_navigation.CurrentPage);
    }

    [Fact]
    public void ShowsLanguageSelection_StartPage_True()
    {
        Assert.True(CreatePage().ShowsLanguageSelection);
    }

    private StartViewModel CreatePage() => TestPages.CreateStart(_navigation, Database);

    /// <summary>
    /// shows keys with their arguments, dates in a fixed format independent of the regional settings
    /// </summary>
    private sealed class FixedFormatLocalizer : LocalizerBase
    {
        public FixedFormatLocalizer() : base(NullLogger<LocalizerBase>.Instance) { }

        public override string? this[string? key] => key switch
        {
            null or "" => null,
            "StartView.LaneCount" or "StartView.LaneCertificationValidUntil" => key + "({0})",
            _ => key,
        };

        public override string Format(string format, params object?[] args)
        {
            return string.Format(System.Globalization.CultureInfo.GetCultureInfo("de-DE"), format, args);
        }
    }
}
