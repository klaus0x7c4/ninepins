using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class VenueFormViewModelTests
{
    private readonly NoopLocalizer _localizer = new();

    [Fact]
    public void Constructor_New_PresetsWithoutChanges()
    {
        var form = new VenueFormViewModel();

        Assert.True(form.IsEmpty);
        Assert.False(form.HasChanges);
        Assert.Equal(4m, form.LaneCount);
        Assert.Null(form.Name);
        Assert.Null(form.LaneSurface.Value);
        Assert.Null(form.LaneClassification.Value);
    }

    [Fact]
    public void Load_Venue_ShowsAllValues()
    {
        var form = new VenueFormViewModel();

        form.Load(CreateVenue());

        Assert.Equal("Kegelsportzentrum Lindental", form.Name);
        Assert.Equal("Lindental", form.Town);
        Assert.Equal(4m, form.LaneCount);
        Assert.Equal(LaneSurface.Segment, form.LaneSurface.Value);
        Assert.Equal(LaneClassification.B, form.LaneClassification.Value);
        Assert.Equal(new DateTime(2027, 3, 31), form.LaneCertificationValidUntil);
        Assert.Equal("Syndur Top", form.PinMaterial);
        Assert.False(form.HasChanges);
    }

    [Fact]
    public void Load_VenueWithoutLaneCount_NoPreset()
    {
        var form = new VenueFormViewModel();

        form.Load(new Venue("Kegelbahn am Markt", "Eichberg"));

        Assert.Null(form.LaneCount);
    }

    [Fact]
    public void IsEmpty_PresetChanged_False()
    {
        var form = new VenueFormViewModel { LaneCount = 6 };

        Assert.False(form.IsEmpty);
        Assert.True(form.HasChanges);
    }

    [Fact]
    public void HasChanges_ValueChanged_True()
    {
        var form = new VenueFormViewModel();
        form.Load(CreateVenue());

        form.LaneClassification = Choice<LaneClassification>.For(LaneClassification.A);

        Assert.True(form.HasChanges);
    }

    [Fact]
    public void HasChanges_OnlyWhitespaceAdded_False()
    {
        var form = new VenueFormViewModel();
        form.Load(CreateVenue());

        form.Town = " Lindental ";
        form.PinMaterial = "Syndur Top ";

        Assert.False(form.HasChanges);
    }

    [Fact]
    public void HasChanges_ChangedBack_False()
    {
        var form = new VenueFormViewModel();
        form.Load(CreateVenue());

        form.LaneCount = 6;
        form.LaneCount = 4;

        Assert.False(form.HasChanges);
    }

    [Fact]
    public void Validate_ValidInput_NoErrors()
    {
        var form = new VenueFormViewModel();
        form.Load(CreateVenue());

        Assert.Empty(form.Validate());
    }

    [Fact]
    public void Validate_NameAndTownMissing_ErrorsAtBothFieldsInFieldOrder()
    {
        var form = new VenueFormViewModel { LaneCount = 4 };

        var errors = form.Validate();

        Assert.Equal(["ValidationError.NameRequired", "ValidationError.TownRequired"], errors.Select(error => error.Get(_localizer)));
        Assert.Equal("ValidationError.NameRequired", form.NameError?.Get(_localizer));
        Assert.Equal("ValidationError.TownRequired", form.TownError?.Get(_localizer));
        Assert.Null(form.LaneCountError);
    }

    [Fact]
    public void Validate_NameTooLong_ErrorWithMaximumLength()
    {
        var form = new VenueFormViewModel { Name = new string('x', Venue.MaxNameLength + 1), Town = "Lindental" };

        var error = Assert.Single(form.Validate());

        Assert.Equal("ValidationError.NameTooLong", error.Get(_localizer));
        Assert.Equal($"Der Name darf höchstens {Venue.MaxNameLength} Zeichen lang sein.", error.Get(CreateGermanLocalizer()));
    }

    [Fact]
    public void Validate_LaneCountZero_ErrorAtLaneCount()
    {
        var form = new VenueFormViewModel { Name = "Kegelbahn am Markt", Town = "Eichberg", LaneCount = 0 };

        form.Validate();

        Assert.Equal("ValidationError.LaneCountInvalid", form.LaneCountError?.Get(_localizer));
    }

    [Fact]
    public void Name_ChangedAfterFailedValidation_ErrorCleared()
    {
        var form = new VenueFormViewModel();
        form.Validate();

        form.Name = "Kegelbahn am Markt";

        Assert.Null(form.NameError);
        Assert.NotNull(form.TownError);
    }

    [Fact]
    public void CreateVenue_ValidInput_VenueWithAllValues()
    {
        var form = new VenueFormViewModel();
        form.Load(CreateVenue());
        form.Name = "  Kegelbahn am Markt ";

        var venue = form.CreateVenue();

        Assert.Equal("Kegelbahn am Markt", venue.Name);
        Assert.Equal(4, venue.LaneCount);
        Assert.Equal(LaneSurface.Segment, venue.LaneSurface);
        Assert.Equal(new DateOnly(2027, 3, 31), venue.LaneCertificationValidUntil);
    }

    [Fact]
    public void ApplyTo_OptionalValuesCleared_VenueWithoutThem()
    {
        var venue = CreateVenue();
        var form = new VenueFormViewModel();
        form.Load(venue);
        form.LaneCount = null;
        form.LaneSurface = Choice<LaneSurface>.For(null);
        form.LaneCertificationValidUntil = null;
        form.PinMaterial = " ";

        form.ApplyTo(venue);

        Assert.Null(venue.LaneCount);
        Assert.Null(venue.LaneSurface);
        Assert.Null(venue.LaneCertificationValidUntil);
        Assert.Null(venue.PinMaterial);
    }

    [Fact]
    public void AcceptChanges_AfterChange_NoChanges()
    {
        var form = new VenueFormViewModel { Name = "Kegelbahn am Markt" };

        form.AcceptChanges();

        Assert.False(form.HasChanges);
    }

    [Fact]
    public void LaneSurfaces_Always_NotSpecifiedFirstThenAllValues()
    {
        var choices = VenueFormViewModel.LaneSurfaces;

        Assert.Null(choices[0].Value);
        Assert.Equal("Common.NotSpecified", choices[0].Text.Get(_localizer));
        Assert.Equal(Enum.GetValues<LaneSurface>().Cast<LaneSurface?>(), choices.Skip(1).Select(choice => choice.Value));
        Assert.Equal("LaneSurface.Segment", Choice<LaneSurface>.For(LaneSurface.Segment).Text.Get(_localizer));
    }

    private static Venue CreateVenue()
    {
        return new Venue("Kegelsportzentrum Lindental", "Lindental")
        {
            LaneCount = 4,
            LaneSurface = LaneSurface.Segment,
            LaneClassification = LaneClassification.B,
            LaneCertificationValidUntil = new DateOnly(2027, 3, 31),
            PinMaterial = "Syndur Top",
        };
    }

    private static Localizer CreateGermanLocalizer()
    {
        return new Localizer(NullLogger<LocalizerBase>.Instance) { CurrentUICulture = CultureInfo.GetCultureInfo("de-DE") };
    }
}
