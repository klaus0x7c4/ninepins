using System.Globalization;
using System.Resources;
using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.I18n;

/// <summary>
/// every domain enum value shown in the UI and every validation error has a text in all languages
/// </summary>
public class DomainTextsTests
{
    private static readonly ResourceManager Texts = new(typeof(Localizer).Namespace + ".Texts", typeof(Localizer).Assembly);

    public static TheoryData<string, string> EnumKeysAndCultures()
    {
        Type[] enums =
        [
            typeof(ValidationError),
            typeof(Gender),
            typeof(LeagueCategory),
            typeof(GameSystem),
            typeof(LaneClassification),
            typeof(LaneSurface),
            typeof(MatchKind),
            typeof(MatchSide),
            typeof(MatchReportState),
            typeof(LineUpRole),
            typeof(StandInMarker),
            typeof(WarningCode),
            typeof(WinCriterion),
            typeof(MasterDataCategory),
            typeof(MasterDataGroup),
        ];
        var data = new TheoryData<string, string>();
        foreach (var culture in new[] { "", "de" })
        {
            foreach (var type in enums)
            {
                foreach (var name in Enum.GetNames(type))
                {
                    data.Add($"{type.Name}.{name}", culture);
                }
            }
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(EnumKeysAndCultures))]
    public void ResourceSet_EnumValue_HasText(string key, string culture)
    {
        // only the resources of exactly this culture, without falling back to the neutral resources
        var resources = Texts.GetResourceSet(CultureInfo.GetCultureInfo(culture), createIfNotExists: true, tryParents: false);

        Assert.NotNull(resources);
        Assert.False(string.IsNullOrWhiteSpace(resources.GetString(key)), $"missing text '{key}' for culture '{culture}'");
    }
}
