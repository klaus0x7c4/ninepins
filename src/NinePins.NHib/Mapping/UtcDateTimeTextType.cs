using System.Data.Common;
using System.Globalization;
using NHibernate.Engine;
using NHibernate.Type;

namespace NinePins.NHib.Mapping;

/// <summary>
/// times (<see cref="DateTime"/>) are UTC in the domain model (e.g. <see cref="Contracts.IArchivable.ArchivedAt"/>)
/// and stored as ISO 8601 text with a "Z" (ADR-0014); loaded as UTC again
/// </summary>
/// <remarks>
/// the column has text affinity, so SQLite returns a string; NHibernate's <see cref="UtcDateTimeType"/> would
/// parse it to local time and only relabel it as UTC. A local value would differ from the UTC value in the
/// entity, so NHibernate's dirty check would update every loaded entry.
/// Created by NHibernate via reflection (custom type of <see cref="Conventions.PropertyConvention"/>).
/// </remarks>
internal sealed class UtcDateTimeTextType : UtcDateTimeType
{
    protected override DateTime GetDateTime(DbDataReader rs, int index, ISessionImplementor session)
    {
        return rs[index] is string text
            ? DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)
            : base.GetDateTime(rs, index, session);
    }
}
