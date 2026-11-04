using NinePins.Contracts.Validation;

namespace NinePins.Contracts.MatchReports;

/// <summary>
/// a finished match report and its parts cannot be changed until the report is reopened
/// </summary>
internal static class MatchReportGuard
{
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public static void InProgress(MatchReport report)
    {
        if (report.IsFinished)
        {
            throw new DomainValidationException(ValidationError.MatchReportFinished);
        }
    }
}
