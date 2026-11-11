using NHibernate;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// master data category "Players": "Last name, First name" with club and age group of the current season;
/// a player can be deleted as long as the player has no playing right and is in no match report; a
/// referenced player is archived instead (ADR-0015)
/// </summary>
public sealed class PlayersViewModel : MasterDataCategoryViewModel
{
    private const string SubtitleSeparator = " · ";

    private static readonly ILocalizable SearchPlaceholderText = new Localized("PlayerForm.Search");

    private readonly PlayerFormViewModel _form;
    private readonly TimeProvider _time;

    public PlayersViewModel(Database database, IDialogService dialogs, ImageImporter importer, TimeProvider time)
        : base(database, dialogs, time)
    {
        ArgumentNullException.ThrowIfNull(time);

        _form = new PlayerFormViewModel(dialogs, importer);
        _time = time;
    }

    public override ILocalizable SearchPlaceholder => SearchPlaceholderText;

    public override ViewModelBase Form => _form;

    protected override bool FormHasChanges => _form.HasChanges;

    protected override IEnumerable<MasterDataListItem> QueryItems(ISession session)
    {
        var (ageGroups, season) = LoadAgeGroups(session);
        _form.SetAgeGroups(ageGroups, season);

        // only the shown values: the photos are not loaded for the list
        return session.Query<Player>()
            .Select(player => new { player.Id, player.FirstName, player.LastName, player.Gender, player.BirthDate, ClubName = player.Club.Name, player.ArchivedAt })
            .ToList()
            .Select(player => new MasterDataListItem(
                player.Id,
                $"{player.LastName}, {player.FirstName}",
                string.Join(SubtitleSeparator, new[] { player.ClubName, FindAgeGroupName(ageGroups, player.Gender, player.BirthDate, season) }.OfType<string>()),
                player.ArchivedAt is not null));
    }

    protected override void LoadForm(ISession session, Guid? id)
    {
        var player = id is { } existing ? session.Get<Player>(existing) : null;
        var clubs = ClubChoices.Load(session, player?.Club.Id);
        if (player is not null)
        {
            _form.Load(player, clubs);
        }
        else
        {
            // several players of one club are usually entered one after the other
            _form.LoadNew(clubs, _form.Club?.Id);
        }
    }

    protected override IReadOnlyList<ILocalizable> ValidateForm() => _form.Validate();

    protected override void AcceptFormChanges() => _form.AcceptChanges();

    protected override Guid SaveForm(ISession session, Guid? id)
    {
        // checked before saving to show the error at the field; the unique index is the safety net
        var passNumber = string.IsNullOrWhiteSpace(_form.PassNumber) ? null : _form.PassNumber.Trim();
        if (passNumber is not null && session.Query<Player>().Any(player => player.PassNumber == passNumber && player.Id != id))
        {
            _form.ShowPassNumberInUse();
            throw new DomainValidationException(ValidationError.PassNumberInUse);
        }

        var club = session.Get<Club>(_form.Club!.Id);
        Player player;
        if (id is { } existing)
        {
            player = session.Get<Player>(existing);
            _form.ApplyTo(player, club);
        }
        else
        {
            player = _form.CreatePlayer(club);
            session.Save(player);
        }

        return player.Id;
    }

    protected override ILocalizable? GetDeleteBlocker(ISession session, Guid id)
    {
        var playingRights = session.Query<PlayingRight>().Count(right => right.Player.Id == id);
        var reports = session.Query<MatchPlayer>().Count(matchPlayer => matchPlayer.Player.Id == id);
        if (playingRights == 0 && reports == 0)
        {
            return null;
        }

        var lines = new LocalizedLines();
        if (playingRights > 0)
        {
            lines.Add(new LocalizedPlural("PlayerForm.UsedByRegistrations", playingRights));
        }
        if (reports > 0)
        {
            lines.Add(new LocalizedPlural("PlayerForm.UsedByReports", reports));
        }
        lines.Add("PlayerForm.CannotDeleteHint");
        return lines;
    }

    protected override ILocalizable GetDeleteQuestion(MasterDataListItem item) =>
        new Localized("PlayerForm.DeleteQuestion", item.Title);

    protected override void Delete(ISession session, Guid id)
    {
        // the photo is deleted with the player (cascade)
        session.Delete(session.Get<Player>(id));
    }

    protected override IArchivable LoadArchivable(ISession session, Guid id) => session.Get<Player>(id);

    /// <returns>the age groups and the current season (<see cref="Season.FindCurrent"/>); the season is null if
    /// there is none</returns>
    private (IReadOnlyList<AgeGroup> AgeGroups, Season? Season) LoadAgeGroups(ISession session)
    {
        var season = Season.FindCurrent(session.Query<Season>().ToList(), _time.GetLocalToday());
        return (session.Query<AgeGroup>().ToList(), season);
    }

    /// <returns>null if there is no season or no matching age group</returns>
    private static string? FindAgeGroupName(IReadOnlyList<AgeGroup> ageGroups, Gender gender, DateOnly birthDate, Season? season)
    {
        if (season is null)
        {
            return null;
        }

        try
        {
            return AgeGroupCalculator.FindAgeGroup(ageGroups, gender, birthDate, season)?.Name;
        }
        catch (DomainValidationException)
        {
            // e.g. born after the season; the form shows the reason
            return null;
        }
    }
}
