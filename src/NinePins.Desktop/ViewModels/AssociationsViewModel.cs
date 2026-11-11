using NHibernate;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// master data category "Associations": name, abbreviation and the checklist of the match reports;
/// associations are not archived (ADR-0015), an association can be deleted as long as no league
/// belongs to it (Q82)
/// </summary>
public sealed class AssociationsViewModel : MasterDataCategoryViewModel
{
    private static readonly ILocalizable SearchPlaceholderText = new Localized("AssociationForm.Search");

    private readonly AssociationFormViewModel _form = new();

    public AssociationsViewModel(Database database, IDialogService dialogs)
        : base(database, dialogs)
    {
    }

    public override ILocalizable SearchPlaceholder => SearchPlaceholderText;

    public override ViewModelBase Form => _form;

    protected override bool FormHasChanges => _form.HasChanges;

    protected override IEnumerable<MasterDataListItem> QueryItems(ISession session)
    {
        return session.Query<Association>()
            .Select(association => new { association.Id, association.Name, association.Abbreviation })
            .ToList()
            .Select(association => new MasterDataListItem(association.Id, association.Name, association.Abbreviation));
    }

    protected override void LoadForm(ISession session, Guid? id)
    {
        _form.Load(id is { } existing ? session.Get<Association>(existing) : null);
    }

    protected override IReadOnlyList<ILocalizable> ValidateForm() => _form.Validate();

    protected override void AcceptFormChanges() => _form.AcceptChanges();

    protected override Guid SaveForm(ISession session, Guid? id)
    {
        Association association;
        if (id is { } existing)
        {
            association = session.Get<Association>(existing);
            _form.ApplyTo(association);
        }
        else
        {
            association = _form.CreateAssociation();
            session.Save(association);
        }

        return association.Id;
    }

    protected override ILocalizable? GetDeleteBlocker(ISession session, Guid id)
    {
        // leagues of all seasons; a report refers to the association of its copied checklist, which differs from
        // the association of its league once the league was moved to another association
        var leagues = session.Query<League>().Count(league => league.Association.Id == id);
        var reports = session.Query<MatchReport>().Count(report => report.Association.Id == id);
        if (leagues == 0 && reports == 0)
        {
            return null;
        }

        var lines = new LocalizedLines();
        if (leagues > 0)
        {
            lines.Add(new LocalizedPlural("AssociationForm.UsedByLeagues", leagues));
        }
        if (reports > 0)
        {
            lines.Add(new LocalizedPlural("AssociationForm.UsedByReports", reports));
        }
        lines.Add("AssociationForm.CannotDeleteHint");
        return lines;
    }

    protected override ILocalizable GetDeleteQuestion(MasterDataListItem item) =>
        new Localized("AssociationForm.DeleteQuestion", item.Title);

    protected override void Delete(ISession session, Guid id)
    {
        session.Delete(session.Get<Association>(id));
    }
}
