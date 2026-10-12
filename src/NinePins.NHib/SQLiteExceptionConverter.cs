using System.Data.SQLite;
using NHibernate.Exceptions;
using NinePins.Contracts.Validation;

namespace NinePins.NHib;

/// <summary>
/// turns violations of unique constraints that implement domain rules into a
/// <see cref="DomainValidationException"/> (ADR-0011): unique pass number, one venue per installation.
/// The constraints are created by the migrations, so the rules also hold for entities saved in the same
/// flush.
/// </summary>
/// <remarks>created by NHibernate via reflection (sql_exception_converter)</remarks>
internal sealed class SQLiteExceptionConverter : ISQLExceptionConverter
{
    private const string UniqueConstraintFailed = "UNIQUE constraint failed: ";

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
            } sqliteException
            && GetViolatedUniqueColumns(sqliteException.Message) is { } columns
            && UniqueConstraintErrors.TryGetValue(columns, out var error))
        {
            return new DomainValidationException(error);
        }

        return SQLStateConverter.HandledNonSpecificException(
            adoExceptionContextInfo.SqlException, adoExceptionContextInfo.Message, adoExceptionContextInfo.Sql);
    }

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
