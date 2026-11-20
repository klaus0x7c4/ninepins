using NHibernate;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// master data category "Clubs": name and logo; a club can be deleted as long as no team and no player
/// belongs to it; a referenced club is archived instead (ADR-0015)
/// </summary>
public sealed class ClubsViewModel : MasterDataCategoryViewModel
{
    private static readonly ILocalizable SearchPlaceholderText = new Localized("ClubForm.Search");

    private readonly ClubFormViewModel _form;
    private readonly MatchReportNotifier _notifier;

    public ClubsViewModel(Database database, IDialogService dialogs, ImageImporter importer, MatchReportNotifier notifier, TimeProvider time)
        : base(database, dialogs, time)
    {
        ArgumentNullException.ThrowIfNull(notifier);

        _form = new ClubFormViewModel(dialogs, importer);
        _notifier = notifier;
    }

    public override ILocalizable SearchPlaceholder => SearchPlaceholderText;

    public override ViewModelBase Form => _form;

    protected override bool FormHasChanges => _form.HasChanges;

    protected override IEnumerable<MasterDataListItem> QueryItems(ISession session)
    {
        // only id and name: the logos are not loaded for the list
        return session.Query<Club>()
            .Select(club => new { club.Id, club.Name, club.ArchivedAt })
            .ToList()
            .Select(club => new MasterDataListItem(club.Id, club.Name, null, club.ArchivedAt is not null));
    }

    protected override void LoadForm(ISession session, Guid? id)
    {
        _form.Load(id is { } existing ? session.Get<Club>(existing) : null);
    }

    protected override IReadOnlyList<ILocalizable> ValidateForm() => _form.Validate();

    protected override void AcceptFormChanges()
    {
        _form.AcceptChanges();
        // an open live score window shows the new logo (Q107)
        _notifier.NotifyClubChanged();
    }

    protected override Guid SaveForm(ISession session, Guid? id)
    {
        Club club;
        if (id is { } existing)
        {
            club = session.Get<Club>(existing);
            _form.ApplyTo(club);
        }
        else
        {
            club = _form.CreateClub();
            session.Save(club);
        }

        return club.Id;
    }

    protected override ILocalizable? GetDeleteBlocker(ISession session, Guid id)
    {
        var teams = session.Query<Team>().Count(team => team.Club.Id == id);
        var players = session.Query<Player>().Count(player => player.Club.Id == id);
        if (teams == 0 && players == 0)
        {
            return null;
        }

        var lines = new LocalizedLines();
        if (teams > 0)
        {
            lines.Add(new LocalizedPlural("ClubForm.UsedByTeams", teams));
        }
        if (players > 0)
        {
            lines.Add(new LocalizedPlural("ClubForm.UsedByPlayers", players));
        }
        lines.Add("ClubForm.CannotDeleteHint");
        return lines;
    }

    protected override ILocalizable GetDeleteQuestion(MasterDataListItem item) =>
        new Localized("ClubForm.DeleteQuestion", item.Title);

    protected override void Delete(ISession session, Guid id)
    {
        // the logo is deleted with the club (cascade)
        session.Delete(session.Get<Club>(id));
    }

    protected override IArchivable LoadArchivable(ISession session, Guid id) => session.Get<Club>(id);
}
