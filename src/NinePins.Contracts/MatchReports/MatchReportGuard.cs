using NinePins.Contracts.Validation;

namespace NinePins.Contracts.MatchReports;

/// <summary>
/// a finished or aborted match report and its parts cannot be changed until the report is reopened
/// </summary>
/// <remarks>
/// the members document only <see cref="ValidationError.MatchReportFinished"/>; an aborted report throws
/// <see cref="ValidationError.MatchReportAborted"/> instead
/// </remarks>
internal static class MatchReportGuard
{
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/>,
    /// <see cref="ValidationError.MatchReportAborted"/></exception>
    public static void InProgress(MatchReport report)
    {
        switch (report.State)
        {
            case MatchReportState.Finished:
                throw new DomainValidationException(ValidationError.MatchReportFinished);
            case MatchReportState.Aborted:
                throw new DomainValidationException(ValidationError.MatchReportAborted);
        }
    }
}
