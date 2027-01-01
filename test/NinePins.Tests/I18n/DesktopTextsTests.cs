using System.Globalization;
using System.Resources;
using NinePins.Desktop.I18n;

namespace NinePins.Tests.I18n;

/// <summary>
/// texts that view models use in code (not checked by the XAML compiler) exist in all languages
/// </summary>
public class DesktopTextsTests
{
    private static readonly ResourceManager Texts = new(typeof(Localizer).Namespace + ".Texts", typeof(Localizer).Assembly);

    [Theory]
    [InlineData("Common.Ok")]
    [InlineData("Common.PdfFailedTitle")]
    [InlineData("Common.PdfNotWritten")]
    [InlineData("Common.PdfNotOpened")]
    [InlineData("MessageBoxView.Details")]
    [InlineData("MessageBoxView.CopyDetails")]
    [InlineData("MessageBoxView.DetailsCopied")]
    [InlineData("MessageBoxView.DetailsHint")]
    [InlineData("ErrorMessageBox.Title")]
    [InlineData("ErrorMessageBox.Text")]
    [InlineData("ProgramName")]
    [InlineData("MasterDataView.Title")]
    [InlineData("SettingsView.Title")]
    [InlineData("StartView.LaneCount")]
    [InlineData("StartView.LaneCertificationValidUntil")]
    [InlineData("Common.NotSpecified")]
    [InlineData("Common.Cancel")]
    [InlineData("MasterDataView.ItemCount.Other")]
    [InlineData("MasterDataView.ItemCount.One")]
    [InlineData("MasterDataView.NewEntryHint")]
    [InlineData("MasterDataView.Delete")]
    [InlineData("MasterDataView.DeleteTitle")]
    [InlineData("MasterDataView.CannotDelete")]
    [InlineData("MasterDataView.ArchiveTitle")]
    [InlineData("MasterDataView.ArchiveQuestion")]
    [InlineData("MasterDataView.ArchiveInsteadHint")]
    [InlineData("AssociationForm.Search")]
    [InlineData("ClubForm.Search")]
    [InlineData("ClubForm.New")]
    [InlineData("ClubForm.Logo")]
    [InlineData("ClubForm.Logo.Hint")]
    [InlineData("ClubForm.Logo.None")]
    [InlineData("ClubForm.Logo.Choose")]
    [InlineData("ClubForm.Logo.ChooseTitle")]
    [InlineData("ClubForm.Logo.Remove")]
    [InlineData("SeasonForm.Search")]
    [InlineData("SeasonForm.New")]
    [InlineData("SeasonForm.UsedByLeagues.One")]
    [InlineData("SeasonForm.UsedByLeagues.Other")]
    [InlineData("SeasonForm.DeleteQuestion")]
    [InlineData("LeagueForm.Search")]
    [InlineData("LeagueForm.New")]
    [InlineData("LeagueForm.PlayersPerTeamCount.One")]
    [InlineData("LeagueForm.PlayersPerTeamCount.Other")]
    [InlineData("LeagueForm.UsedByTeams.One")]
    [InlineData("LeagueForm.UsedByTeams.Other")]
    [InlineData("LeagueForm.PlayingRightCount.One")]
    [InlineData("LeagueForm.PlayingRightCount.Other")]
    [InlineData("LeagueForm.RemoveTeamQuestion.One")]
    [InlineData("LeagueForm.RemoveTeamQuestion.Other")]
    [InlineData("LeagueForm.UsedByReports.One")]
    [InlineData("LeagueForm.UsedByReports.Other")]
    [InlineData("LeagueForm.CannotDeleteHint")]
    [InlineData("LeagueForm.DeleteQuestion")]
    [InlineData("PlayerForm.Search")]
    [InlineData("PlayerForm.New")]
    [InlineData("PlayerForm.AgeGroup")]
    [InlineData("PlayerForm.NoAgeGroup")]
    [InlineData("PlayerForm.Photo")]
    [InlineData("PlayerForm.Photo.Hint")]
    [InlineData("PlayerForm.Photo.None")]
    [InlineData("PlayerForm.Photo.Choose")]
    [InlineData("PlayerForm.Photo.ChooseTitle")]
    [InlineData("PlayerForm.Photo.Remove")]
    [InlineData("PlayerForm.UsedByRegistrations.One")]
    [InlineData("PlayerForm.UsedByRegistrations.Other")]
    [InlineData("PlayerForm.UsedByReports.One")]
    [InlineData("PlayerForm.UsedByReports.Other")]
    [InlineData("PlayerForm.CannotDeleteHint")]
    [InlineData("PlayerForm.DeleteQuestion")]
    [InlineData("TeamForm.Search")]
    [InlineData("TeamForm.New")]
    [InlineData("TeamForm.NotRegistered")]
    [InlineData("TeamForm.NotRegisteredShort")]
    [InlineData("TeamForm.RemoveRegistration")]
    [InlineData("TeamForm.RemoveRegistrationTitle")]
    [InlineData("TeamForm.RemoveRegistrationQuestion.One")]
    [InlineData("TeamForm.RemoveRegistrationQuestion.Other")]
    [InlineData("TeamForm.UsedByReports.One")]
    [InlineData("TeamForm.UsedByReports.Other")]
    [InlineData("TeamForm.DeleteQuestion")]
    [InlineData("TeamForm.TakeOverConfirm.One")]
    [InlineData("TeamForm.TakeOverConfirm.Other")]
    [InlineData("AgeGroupForm.Search")]
    [InlineData("AgeGroupForm.New")]
    [InlineData("AgeGroupForm.AgeRange.Between")]
    [InlineData("AgeGroupForm.AgeRange.From")]
    [InlineData("AgeGroupForm.AgeRange.UpTo")]
    [InlineData("AgeGroupForm.AgeRange.Any")]
    [InlineData("AgeGroupForm.Validity.Between")]
    [InlineData("AgeGroupForm.Validity.From")]
    [InlineData("AgeGroupForm.Validity.Until")]
    [InlineData("AgeGroupForm.DeleteQuestion")]
    [InlineData("ClubForm.UsedByTeams.One")]
    [InlineData("ClubForm.UsedByTeams.Other")]
    [InlineData("ClubForm.UsedByPlayers.One")]
    [InlineData("ClubForm.UsedByPlayers.Other")]
    [InlineData("ClubForm.CannotDeleteHint")]
    [InlineData("ClubForm.DeleteQuestion")]
    [InlineData("FilePicker.Images")]
    [InlineData("FilePicker.AllFiles")]
    [InlineData("AssociationForm.New")]
    [InlineData("AssociationForm.UsedByLeagues.One")]
    [InlineData("AssociationForm.UsedByLeagues.Other")]
    [InlineData("AssociationForm.UsedByReports.One")]
    [InlineData("AssociationForm.UsedByReports.Other")]
    [InlineData("AssociationForm.CannotDeleteHint")]
    [InlineData("AssociationForm.DeleteQuestion")]
    [InlineData("UnsavedChangesMessageBox.Title")]
    [InlineData("UnsavedChangesMessageBox.Text")]
    [InlineData("UnsavedChangesMessageBox.Discard")]
    [InlineData("UnsavedChangesMessageBox.Correct")]
    [InlineData("AboutView.Title")]
    [InlineData("AboutView.Build")]
    [InlineData("AboutView.BuildCommit")]
    [InlineData("AboutView.BuiltOn")]
    [InlineData("AboutView.Copy")]
    [InlineData("AboutView.Copied")]
    [InlineData("LicenseView.Title")]
    [InlineData("ThirdPartyComponentKind.Library")]
    [InlineData("ThirdPartyComponentKind.Font")]
    [InlineData("ThirdPartyComponentKind.Runtime")]
    [InlineData("DataDirectorySource.Default")]
    [InlineData("DataDirectorySource.PortableFile")]
    [InlineData("DataDirectorySource.EnvironmentVariable")]
    [InlineData("LiveScoreView.AbortedScore")]
    [InlineData("LiveScoreView.AdditionalEven")]
    [InlineData("LiveScoreView.AdditionalFor")]
    [InlineData("LiveScoreView.AdditionalPending")]
    [InlineData("LiveScoreView.ComparableLanes")]
    [InlineData("LiveScoreView.Date")]
    [InlineData("LiveScoreView.DifferenceEven")]
    [InlineData("LiveScoreView.DifferenceFor")]
    [InlineData("LiveScoreView.DifferenceLine")]
    [InlineData("LiveScoreView.DifferenceMinus")]
    [InlineData("LiveScoreView.DifferencePlus")]
    [InlineData("LiveScoreView.FinalScore")]
    [InlineData("LiveScoreView.IntermediateScore")]
    [InlineData("LiveScoreView.LeadFor")]
    [InlineData("LiveScoreView.Level")]
    [InlineData("LiveScoreView.MatchDay")]
    [InlineData("LiveScoreView.MatchPointsUnit")]
    [InlineData("LiveScoreView.NoValue")]
    [InlineData("LiveScoreView.PinsScore")]
    [InlineData("LiveScoreView.PinsUnit")]
    [InlineData("LiveScoreView.PointsScore")]
    [InlineData("LiveScoreView.ScoreLabel")]
    [InlineData("LiveScoreView.Start")]
    [InlineData("LiveScoreView.UpdatedAt")]
    [InlineData("LiveScoreWindow.Title")]
    [InlineData("LiveScoreState.Live")]
    [InlineData("LiveScoreState.Final")]
    [InlineData("LiveScoreState.Aborted")]
    [InlineData("LiveScoreView.LanesPlayed.Throws120")]
    [InlineData("LiveScoreView.AllLanesPlayed.Throws120")]
    [InlineData("LiveScoreView.LanesPlayed.Throws100")]
    [InlineData("LiveScoreView.AllLanesPlayed.Throws100")]
    [InlineData("LiveScoreView.LanesPlayed.Throws200")]
    [InlineData("LiveScoreView.AllLanesPlayed.Throws200")]
    public void ResourceSet_KeyUsedInCode_HasTextInAllLanguages(string key)
    {
        foreach (var culture in new[] { "", "de" })
        {
            // only the resources of exactly this culture, without falling back to the neutral resources
            var resources = Texts.GetResourceSet(CultureInfo.GetCultureInfo(culture), createIfNotExists: true, tryParents: false);

            Assert.NotNull(resources);
            Assert.False(string.IsNullOrWhiteSpace(resources.GetString(key)), $"missing text '{key}' for culture '{culture}'");
        }
    }

    [Fact]
    public void ResourceSet_PluralText_HasAllCategoriesInAllLanguages()
    {
        var suffixes = Enum.GetNames<PluralCategory>().Select(category => "." + category).ToList();
        foreach (var culture in new[] { "", "de" })
        {
            var resources = Texts.GetResourceSet(CultureInfo.GetCultureInfo(culture), createIfNotExists: true, tryParents: false);
            Assert.NotNull(resources);
            var keys = resources.Cast<System.Collections.DictionaryEntry>().Select(entry => (string)entry.Key).ToHashSet();

            // a key ending with ".One" is a plural text (".Other" alone may also be an enum value)
            var one = "." + PluralCategory.One;
            var pluralKeys = keys.Where(key => key.EndsWith(one, StringComparison.Ordinal)).Select(key => key[..^one.Length]);

            foreach (var pluralKey in pluralKeys)
            {
                Assert.All(suffixes, suffix => Assert.True(keys.Contains(pluralKey + suffix),
                    $"missing plural text '{pluralKey}{suffix}' for culture '{culture}'"));
            }
        }
    }
}
