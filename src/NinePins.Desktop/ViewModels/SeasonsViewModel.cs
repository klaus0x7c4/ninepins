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
/// master data category "Seasons": name and period, the newest season first; a new season is suggested
/// as the sports year after the newest one (Q37). Seasons are not archived (ADR-0015), a season can be
/// deleted as long as no league belongs to it.
/// </summary>
public sealed class SeasonsViewModel : MasterDataCategoryViewModel
{
    private static readonly ILocalizable SearchPlaceholderText = new Localized("SeasonForm.Search");

    private readonly SeasonFormViewModel _form = new();
    private readonly TimeProvider _time;

    public SeasonsViewModel(Database database, IDialogService dialogs, TimeProvider time)
        : base(database, dialogs)
    {
        ArgumentNullException.ThrowIfNull(time);

        _time = time;
    }

    public override ILocalizable SearchPlaceholder => SearchPlaceholderText;

    public override ViewModelBase Form => _form;

    protected override bool FormHasChanges => _form.HasChanges;

    protected override IEnumerable<MasterDataListItem> QueryItems(ISession session)
    {
        // the period in the format of the current culture, as the other dates of the app
        return session.Query<Season>()
            .OrderByDescending(season => season.StartDate)
            .Select(season => new { season.Id, season.Name, season.StartDate, season.EndDate })
            .ToList()
            .Select(season => new MasterDataListItem(
                season.Id,
                season.Name,
                string.Format(CultureInfo.CurrentCulture, "{0:d} – {1:d}", season.StartDate, season.EndDate)));
    }

    /// <summary>
    /// the newest season first, as sorted by <see cref="QueryItems"/>
    /// </summary>
    protected override IEnumerable<MasterDataListItem> Sort(IEnumerable<MasterDataListItem> items) => items;

    protected override void LoadForm(ISession session, Guid? id)
    {
        if (id is { } existing)
        {
            _form.Load(session.Get<Season>(existing));
        }
        else
        {
            _form.LoadNew(SuggestNext(session));
        }
    }

    protected override IReadOnlyList<ILocalizable> ValidateForm() => _form.Validate();

    protected override void AcceptFormChanges() => _form.AcceptChanges();

    protected override Guid SaveForm(ISession session, Guid? id)
    {
        Season season;
        if (id is { } existing)
        {
            season = session.Get<Season>(existing);
            _form.ApplyTo(season);
        }
        else
        {
            season = _form.CreateSeason();
            session.Save(season);
        }

        return season.Id;
    }

    protected override ILocalizable? GetDeleteBlocker(ISession session, Guid id)
    {
        // the reports belong to a league, so they are covered as well
        var leagues = session.Query<League>().Count(league => league.Season.Id == id);
        return leagues == 0 ? null : new LocalizedPlural("SeasonForm.UsedByLeagues", leagues);
    }

    protected override ILocalizable GetDeleteQuestion(MasterDataListItem item) =>
        new Localized("SeasonForm.DeleteQuestion", item.Title);

    protected override void Delete(ISession session, Guid id)
    {
        session.Delete(session.Get<Season>(id));
    }

    /// <summary>
    /// the sports year after the newest season; the current sports year if there is no season yet
    /// </summary>
    /// <returns>null if the year is out of range</returns>
    private Season? SuggestNext(ISession session)
    {
        var newestEnd = session.Query<Season>()
            .OrderByDescending(season => season.EndDate)
            .Select(season => season.EndDate)
            .Take(1)
            .ToList();
        var day = newestEnd.Count > 0 ? newestEnd[0].AddDays(1) : _time.GetLocalToday();
        try
        {
            return Season.CreateSportsYearContaining(day);
        }
        catch (DomainValidationException)
        {
            return null;
        }
    }
}
