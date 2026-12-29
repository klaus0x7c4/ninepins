using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using NHibernate;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// an area of the report page (ADR-0020): shows the report and stores every change in a session of its own
/// </summary>
public abstract partial class MatchReportAreaViewModel : ViewModelBase
{
    private readonly ILogger _log;

    protected MatchReportAreaViewModel(Database database, ILogger log)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(log);
        Database = database;
        _log = log;
    }

    /// <summary>
    /// raised after a change, with the report still attached to its session; the page updates the score and the
    /// other areas
    /// </summary>
    public event EventHandler<MatchReport>? ReportChanged;

    /// <summary>
    /// the tab of the area
    /// </summary>
    public abstract MatchReportArea Area { get; }

    /// <summary>
    /// id of the shown report; set by <see cref="Show"/>
    /// </summary>
    public Guid ReportId { get; protected set; }

    /// <summary>
    /// input that is not stored because it is incomplete or the report rejects it
    /// </summary>
    public virtual bool HasPendingInput => false;

    /// <summary>
    /// progress shown in the button while its PDF is created and opened; null if none
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? PdfStatus { get; private set; }

    protected Database Database { get; }

    /// <summary>
    /// for <see cref="Documents.MatchDocumentOpener.OpenAsync"/>
    /// </summary>
    protected void ShowPdfStatus(ILocalizable? status) => PdfStatus = status;

    /// <summary>
    /// the stored values are being shown (<see cref="ShowStoredValues"/>): a changed field is no input of the user
    /// and is not stored
    /// </summary>
    protected bool IsShowing { get; private set; }

    /// <summary>
    /// shows <paramref name="report"/>; input that is not stored is kept
    /// </summary>
    public abstract void Show(MatchReport report);

    /// <summary>
    /// the input that is not stored, e.g. "Start: enter a time like 13:05"
    /// </summary>
    public virtual IReadOnlyList<ILocalizable> GetPendingInput() => [];

    /// <summary>
    /// discards the input that is not stored and shows the stored values again
    /// </summary>
    public virtual void DiscardPendingInput()
    {
    }

    /// <summary>
    /// forgets the data loaded from the master data, e.g. the leagues to choose; called when the page is shown
    /// again, as the master data may have been changed on another page
    /// </summary>
    public virtual void ForgetMasterData()
    {
    }

    /// <summary>
    /// changes the stored report in a session and a transaction of its own, runs <paramref name="committed"/>,
    /// shows the changed report and raises <see cref="ReportChanged"/>; the report of this session is shown, so it
    /// is not loaded again
    /// </summary>
    /// <param name="committed">runs after the change is stored and before the report is shown, e.g. clears the
    /// error of the field</param>
    /// <exception cref="DomainValidationException">the change breaks a rule of the domain; nothing is stored and
    /// nothing shown</exception>
    protected void Change(Action<ISession, MatchReport> change, Action? committed = null)
    {
        ArgumentNullException.ThrowIfNull(change);

        using var session = Database.OpenSession();
        MatchReport report;
        using (var transaction = session.BeginTransaction())
        {
            report = LoadReport(session);
            change(session, report);
            transaction.Commit();
        }
        committed?.Invoke();
        Show(report);
        ReportChanged?.Invoke(this, report);
    }

    /// <summary>
    /// runs <paramref name="show"/> with <see cref="IsShowing"/> set, so the fields it fills are not stored again
    /// </summary>
    protected void ShowStoredValues(Action show)
    {
        ArgumentNullException.ThrowIfNull(show);

        IsShowing = true;
        try
        {
            show();
        }
        finally
        {
            IsShowing = false;
        }
    }

    /// <summary>
    /// <see cref="Store"/> unless the field was changed by <see cref="ShowStoredValues"/>
    /// </summary>
    protected void StoreUnlessShowing(string field, Action<MatchReport> change, Action<ILocalizable?> setError)
    {
        if (!IsShowing)
        {
            Store(field, (_, report) => change(report), setError);
        }
    }

    /// <summary>
    /// stores the input of a field with <see cref="Change"/>; an error of the domain rules is shown at the field,
    /// the input stays and nothing is stored
    /// </summary>
    /// <param name="committed">runs after the change is stored, e.g. suggests copying the master data again</param>
    protected virtual void Store(string field, Action<ISession, MatchReport> change, Action<ILocalizable?> setError,
        Action? committed = null)
    {
        ArgumentNullException.ThrowIfNull(setError);

        try
        {
            Change(change, () =>
            {
                _log.LogInformation("{Field} of match report {Id} changed", field, ReportId);
                setError(null);
                committed?.Invoke();
            });
        }
        catch (DomainValidationException exception)
        {
            _log.LogWarning("{Field} of match report {Id} not changed: {Error}", field, ReportId, exception.Error);
            setError(exception.ToLocalizable());
        }
    }

    /// <summary>
    /// shows the stored report and raises <see cref="ReportChanged"/>
    /// </summary>
    protected void Reload()
    {
        using var session = Database.OpenSession();
        var report = LoadReport(session);
        Show(report);
        ReportChanged?.Invoke(this, report);
    }

    /// <summary>
    /// shows the stored report without raising <see cref="ReportChanged"/>, e.g. after discarding input
    /// </summary>
    protected void ShowStored()
    {
        using var session = Database.OpenSession();
        Show(LoadReport(session));
    }

    protected MatchReport LoadReport(ISession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session.Get<MatchReport>(ReportId)
            ?? throw new InvalidOperationException($"Match report {ReportId} not found");
    }
}
