using System.Globalization;
using NHibernate;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// master data category "Age groups": sorted by gender and age, each with its age range and validity (Q30,
/// Q48). Age groups are not archived but limited by their validity (ADR-0015); nothing refers to them, the
/// match reports keep a copy of the name (Q53), so an age group can always be deleted.
/// </summary>
public sealed class AgeGroupsViewModel : MasterDataCategoryViewModel
{
    private const string SubtitleSeparator = " · ";

    private static readonly ILocalizable SearchPlaceholderText = new Localized("AgeGroupForm.Search");

    private readonly AgeGroupFormViewModel _form = new();
    private readonly ILocalizer _localizer;

    public AgeGroupsViewModel(Database database, IDialogService dialogs, ILocalizer localizer)
        : base(database, dialogs)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        _localizer = localizer;
    }

    public override ILocalizable SearchPlaceholder => SearchPlaceholderText;

    public override ViewModelBase Form => _form;

    protected override bool FormHasChanges => _form.HasChanges;

    protected override IEnumerable<MasterDataListItem> QueryItems(ISession session)
    {
        var byName = StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);
        return session.Query<AgeGroup>()
            .ToList()
            .OrderBy(ageGroup => ageGroup.Gender)
            .ThenBy(ageGroup => ageGroup.MinimumAge ?? -1)
            .ThenBy(ageGroup => ageGroup.Name, byName)
            .Select(ageGroup => new MasterDataListItem(ageGroup.Id, ageGroup.Name, Subtitle(ageGroup)));
    }

    /// <summary>
    /// by gender and age, as sorted by <see cref="QueryItems"/>
    /// </summary>
    protected override IEnumerable<MasterDataListItem> Sort(IEnumerable<MasterDataListItem> items) => items;

    protected override void LoadForm(ISession session, Guid? id)
    {
        _form.Load(id is { } existing ? session.Get<AgeGroup>(existing) : null);
    }

    protected override IReadOnlyList<ILocalizable> ValidateForm() => _form.Validate();

    protected override void AcceptFormChanges() => _form.AcceptChanges();

    protected override Guid SaveForm(ISession session, Guid? id)
    {
        // loaded before the change, so no query flushes the changed age group
        var all = session.Query<AgeGroup>().ToList();
        AgeGroup ageGroup;
        if (id is { } existing)
        {
            ageGroup = all.Single(candidate => candidate.Id == existing);
            _form.ApplyTo(ageGroup);
        }
        else
        {
            ageGroup = _form.CreateAgeGroup();
        }

        try
        {
            ageGroup.CheckNoOverlap(all);
        }
        catch (DomainValidationException exception)
        {
            // shown at the age range; the transaction is not committed, so nothing is stored
            _form.ShowOverlap(exception.ToLocalizable());
            throw;
        }

        if (id is null)
        {
            session.Save(ageGroup);
        }
        return ageGroup.Id;
    }

    protected override ILocalizable? GetDeleteBlocker(ISession session, Guid id) => null;

    protected override ILocalizable GetDeleteQuestion(MasterDataListItem item) =>
        new Localized("AgeGroupForm.DeleteQuestion", item.Title);

    protected override void Delete(ISession session, Guid id)
    {
        session.Delete(session.Get<AgeGroup>(id));
    }

    /// <returns>e.g. "male · 50–59 years · valid until 30.06.2026"</returns>
    private string Subtitle(AgeGroup ageGroup)
    {
        var parts = new List<ILocalizable>
        {
            new Localized($"{nameof(Gender)}.{ageGroup.Gender}"),
            AgeRangeText(ageGroup.MinimumAge, ageGroup.MaximumAge),
        };
        if (ValidityText(ageGroup.ValidFrom, ageGroup.ValidUntil) is { } validity)
        {
            parts.Add(validity);
        }
        return new LocalizedJoin(SubtitleSeparator, parts).Get(_localizer) ?? string.Empty;
    }

    private static Localized AgeRangeText(int? minimumAge, int? maximumAge) => (minimumAge, maximumAge) switch
    {
        ({ } min, { } max) => new Localized("AgeGroupForm.AgeRange.Between", min, max),
        ({ } min, null) => new Localized("AgeGroupForm.AgeRange.From", min),
        (null, { } max) => new Localized("AgeGroupForm.AgeRange.UpTo", max),
        _ => new Localized("AgeGroupForm.AgeRange.Any"),
    };

    private static Localized? ValidityText(DateOnly? validFrom, DateOnly? validUntil) => (validFrom, validUntil) switch
    {
        ({ } from, { } until) => new Localized("AgeGroupForm.Validity.Between", from, until),
        ({ } from, null) => new Localized("AgeGroupForm.Validity.From", from),
        (null, { } until) => new Localized("AgeGroupForm.Validity.Until", until),
        _ => null,
    };
}
