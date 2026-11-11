namespace NinePins.Contracts;

/// <summary>
/// master data that are archived instead of deleted once they are referenced (ADR-0015): players, teams and
/// clubs. Archived entries are hidden in selection lists; existing references and match reports stay.
/// </summary>
public interface IArchivable
{
    /// <summary>
    /// when the entry was archived (UTC); null: active
    /// </summary>
    DateTime? ArchivedAt { get; }

    bool IsArchived { get; }

    /// <summary>
    /// archives the entry; an archived entry keeps its first time
    /// </summary>
    /// <param name="utcNow">the current time from the <see cref="TimeProvider"/></param>
    /// <exception cref="ArgumentException"><paramref name="utcNow"/> is not UTC</exception>
    void Archive(DateTime utcNow);

    /// <summary>
    /// makes an archived entry active again
    /// </summary>
    void Restore();
}
