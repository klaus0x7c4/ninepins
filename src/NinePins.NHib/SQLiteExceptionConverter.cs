using System.Data.SQLite;
using NHibernate.Exceptions;
using NinePins.Contracts.Validation;

namespace NinePins.NHib;

/// <summary>
/// turns violations of unique constraints that implement domain rules, and foreign key violations when
/// deleting referenced master data (<see cref="ValidationError.StillInUse"/>), into a
/// <see cref="DomainValidationException"/> (ADR-0011): unique pass number, one venue per installation.
/// The constraints are created by the migrations, so the rules also hold for entities saved in the same
/// flush.
/// </summary>
/// <remarks>created by NHibernate via reflection (sql_exception_converter)</remarks>
internal sealed class SQLiteExceptionConverter : ISQLExceptionConverter
{
    private const string UniqueConstraintFailed = "UNIQUE constraint failed: ";
    private const string ForeignKeyConstraintFailed = "FOREIGN KEY constraint failed";

    /// <summary>
    /// columns of a unique constraint as reported by SQLite ("Table.Column") → violated domain rule
    /// </summary>
    private static readonly Dictionary<string, ValidationError> UniqueConstraintErrors = new(StringComparer.Ordinal)
    {
        ["Player.PassNumber"] = ValidationError.PassNumberInUse,
        ["Venue.SingleRow"] = ValidationError.VenueAlreadyExists,
    };

    public Exception Convert(AdoExceptionContextInfo adoExceptionContextInfo)
    {
        if (ADOExceptionHelper.ExtractDbException(adoExceptionContextInfo.SqlException) is SQLiteException
            {
                ResultCode: SQLiteErrorCode.Constraint,
            } sqliteException)
        {
            if (GetViolatedUniqueColumns(sqliteException.Message) is { } columns
                && UniqueConstraintErrors.TryGetValue(columns, out var error))
            {
                return new DomainValidationException(error);
            }

            // the safety net for deleting referenced master data (ADR-0015); on an insert or update the referenced
            // entry is missing, e.g. deleted by another instance of the app meanwhile, which is not "still in use"
            if (sqliteException.Message.Contains(ForeignKeyConstraintFailed, StringComparison.Ordinal)
                && IsDelete(adoExceptionContextInfo.Sql))
            {
                return new DomainValidationException(ValidationError.StillInUse);
            }
        }

        return SQLStateConverter.HandledNonSpecificException(
            adoExceptionContextInfo.SqlException, adoExceptionContextInfo.Message, adoExceptionContextInfo.Sql);
    }

    private static bool IsDelete(string? sql) =>
        sql is not null && sql.TrimStart().StartsWith("DELETE", StringComparison.OrdinalIgnoreCase);

    /// <returns>e.g. "Player.PassNumber" for the message "... UNIQUE constraint failed: Player.PassNumber"</returns>
    private static string? GetViolatedUniqueColumns(string message)
    {
        var start = message.IndexOf(UniqueConstraintFailed, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }
        var columns = message[(start + UniqueConstraintFailed.Length)..];
        var end = columns.IndexOfAny(['\r', '\n']);
        return (end < 0 ? columns : columns[..end]).Trim();
    }
}
