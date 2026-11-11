namespace NinePins.Contracts;

/// <summary>
/// base class of the master data that are archived instead of deleted (<see cref="IArchivable"/>, ADR-0015)
/// </summary>
/// <remarks>
/// not mapped on its own: its members are columns in the table of each derived entity
/// </remarks>
public abstract class ArchivableEntity : Entity, IArchivable
{
    private DateTime? _archivedAt;

    /// <inheritdoc/>
    public virtual DateTime? ArchivedAt => _archivedAt;

    /// <inheritdoc/>
    public virtual bool IsArchived => ArchivedAt is not null;

    /// <inheritdoc/>
    public virtual void Archive(DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("The time must be UTC.", nameof(utcNow));
        }

        _archivedAt ??= utcNow;
    }

    /// <inheritdoc/>
    public virtual void Restore() => _archivedAt = null;
}
