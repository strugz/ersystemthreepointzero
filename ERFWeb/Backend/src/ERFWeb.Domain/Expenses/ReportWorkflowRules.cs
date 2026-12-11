namespace ERFWeb.Domain.Expenses;

/// <summary>
/// Pure lifecycle rules for an expense report (ERF) from the employee's side:
/// when it may be edited, filed, reopened, or deleted, and what filing requires.
/// </summary>
public static class ReportWorkflowRules
{
    /// <summary>A report is editable only while it is not in the approval pipeline.</summary>
    public static bool CanEdit(ReportStatus status) =>
        status is ReportStatus.New or ReportStatus.Returned;

    /// <summary>Filing (and re-filing after a return) is allowed from the same states as editing.</summary>
    public static bool CanFile(ReportStatus status) => CanEdit(status);

    /// <summary>
    /// The claimant may pull a filed report back only before any approver has acted (plan
    /// "claimant cancel before L1 approval"); once an approver has acted, amounts are locked (9.6)
    /// and only a return by an approver reopens it. Reopening supersedes the current cycle, so
    /// approval restarts from step 1 when it is filed again.
    /// </summary>
    public static bool CanReopen(ReportStatus status, bool anyApproverActed) =>
        status == ReportStatus.ForApproval && !anyApproverActed;

    /// <summary>Only a never-filed report can be deleted outright.</summary>
    public static bool CanDelete(ReportStatus status, DateTimeOffset? filedAt) =>
        status == ReportStatus.New && filedAt is null;

    /// <summary>Only a Liquidation of Cash Advance carries the CASH ADVANCE RECEIVED block.</summary>
    public static bool UsesCashAdvance(ReportType type) => type == ReportType.CashAdvanceLiquidation;

    /// <summary>Only a Replenishment of Revolving Fund carries the "IF WITH REVOLVING FUND" amount.</summary>
    public static bool UsesRevolvingFund(ReportType type) => type == ReportType.RevolvingFund;

    /// <summary>
    /// The report period is required on every header save: both dates, Date To on or after Date From.
    /// Returns field name to message; empty when the period is valid.
    /// </summary>
    public static IReadOnlyDictionary<string, string> ReportPeriodErrors(DateOnly? dateFrom, DateOnly? dateTo)
    {
        var errors = new Dictionary<string, string>();
        if (dateFrom is null)
        {
            errors["dateFrom"] = "Date From is required.";
        }

        if (dateTo is null)
        {
            errors["dateTo"] = "Date To is required.";
        }
        else if (dateFrom is not null && dateTo < dateFrom)
        {
            errors["dateTo"] = "Date To must be on or after Date From.";
        }

        return errors;
    }

    /// <summary>
    /// Pre-conditions for filing. Returns human-readable reasons; empty when the report may be filed.
    /// <paramref name="hasReportPeriod"/> is false for a draft saved without dates before they were required.
    /// </summary>
    public static IReadOnlyList<string> FilingBlockers(
        ReportStatus status,
        int activeLineCount,
        int approverCount,
        string? purpose,
        ReportType reportType,
        decimal cashAdvanceAmount,
        decimal revolvingFundAmount,
        bool coolingPeriodElapsed = true,
        string? routingProblem = null,
        IReadOnlyList<string>? categoryProblems = null,
        IReadOnlyList<string>? workWithProblems = null,
        IReadOnlyList<string>? mealProblems = null,
        bool hasReportPeriod = true)
    {
        var reasons = new List<string>();

        if (!coolingPeriodElapsed)
        {
            reasons.Add("Your account is still within its cooling period after registration. Filing opens once the period has elapsed.");
        }

        if (!CanFile(status))
        {
            reasons.Add($"A report in status '{status}' cannot be filed.");
        }

        if (activeLineCount == 0)
        {
            reasons.Add("No expense data to file. Add at least one expense line.");
        }

        if (approverCount == 0)
        {
            reasons.Add(routingProblem ?? "No approval route is configured for your account. Ask an administrator to assign your approvers.");
        }

        if (string.IsNullOrWhiteSpace(purpose))
        {
            reasons.Add("Purpose is required.");
        }

        if (!hasReportPeriod)
        {
            reasons.Add("The report period is required. Set Date From and Date To in Report details.");
        }

        if (UsesCashAdvance(reportType) && cashAdvanceAmount <= 0)
        {
            reasons.Add("A cash advance amount is required for a Liquidation of Cash Advance report.");
        }

        if (UsesRevolvingFund(reportType) && revolvingFundAmount <= 0)
        {
            reasons.Add("A revolving fund amount is required for a Replenishment of Revolving Fund report.");
        }

        // Finance rules: categories switched off, and documents a category needs (CategoryDocumentRules).
        if (categoryProblems is not null)
        {
            reasons.AddRange(categoryProblems);
        }

        // Finance requirement 2: lines another employee's filed Work With tag already covers (WorkWithMealRules).
        if (workWithProblems is not null)
        {
            reasons.AddRange(workWithProblems);
        }

        // A meal claimed twice on one day (DuplicateMealRules).
        if (mealProblems is not null)
        {
            reasons.AddRange(mealProblems);
        }

        return reasons;
    }
}
