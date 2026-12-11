namespace ERFWeb.Domain;

/// <summary>
/// Additive application roles (RBAC v0.6). Every user holds <see cref="Employee"/>; the other
/// roles are granted by a System Administrator, take effect at once, and stack, subject to
/// <c>RoleRules</c>.
/// </summary>
public enum UserRole
{
    Employee,
    SignatoryLevel1,
    SignatoryLevel2,
    Finance,
    ExpenseVerifier,
    SystemAdministrator,
}

/// <summary>Lifecycle of a role grant: Active from the moment it is granted until revoked.</summary>
public enum RoleGrantStatus
{
    Active,
    Revoked,
}

/// <summary>The kind of expense report, matching the official ERF categories.</summary>
public enum ReportType
{
    RevolvingFund,
    CashAdvanceLiquidation,
    Reimbursement,
}

/// <summary>Lifecycle status of an expense report (ERF).</summary>
public enum ReportStatus
{
    New,
    ForApproval,
    Returned,
    Approved,

    /// <summary>Refused on merit by an approver. Final: the claimant cannot edit, re-file, or reopen it.</summary>
    Rejected,
}

/// <summary>Status of a single approval step in an approval cycle.</summary>
public enum ApprovalStatus
{
    Pending,
    Approved,
    Returned,
    Superseded,
    Rejected,

    /// <summary>A Level 1 step a Level 2 approved past with a recorded reason.</summary>
    Overridden,
}

/// <summary>Finance physical-receipt tracking status for an approved report.</summary>
public enum FinanceStatus
{
    /// <summary>Approved; physical receipts not received yet.</summary>
    Pending,

    /// <summary>Some receipts arrived; Finance is waiting for the rest.</summary>
    ReceiptsIncomplete,

    /// <summary>All receipts received. Confirmed once and never reverted.</summary>
    ReceiptsReceived,

    /// <summary>Released for payment. Final.</summary>
    ClearedForPayment,
}

/// <summary>
/// Lifecycle of a verification request (plan Flow 6). Open waits for a verifier; InProgress is
/// picked up; Found holds a Not Verified finding waiting for Finance to query Level 2; Queried waits
/// for Level 2's decision; Closed is resolved. While any request is unresolved the report cannot
/// be cleared for payment.
/// </summary>
public enum VerificationStatus
{
    Open,
    InProgress,
    Found,
    Queried,
    Closed,
}

/// <summary>The Expense Verifier's finding. Recorded once and never changed (9.17).</summary>
public enum VerificationFinding
{
    Verified,
    VerifiedWithNote,
    NotVerified,
}

/// <summary>Level 2's decision on a query about a Not Verified finding.</summary>
public enum QueryDisposition
{
    /// <summary>Let the expense through; Finance carries on.</summary>
    Resume,

    /// <summary>Send the report back to the employee for correction; approval restarts on re-filing.</summary>
    Return,

    /// <summary>Refuse the report. Final.</summary>
    Reject,
}

/// <summary>Whether an expense line is local travel or foreign.</summary>
public enum ExpenseType
{
    Local,
    Foreign,
}

/// <summary>Expense line category. Drives the R47 column the amount is bucketed into.</summary>
public enum ExpenseCategory
{
    Meals,
    Transportation,
    Toll,
    Parking,
    Others,
    Representation,

    /// <summary>Finance rule: needs an approved Activity Request Form attachment. Prints under OTHERS.</summary>
    Sponsorship,

    /// <summary>Finance rule: needs an ISO-registered attendance sheet attachment. Prints under OTHERS.</summary>
    Demo,

    /// <summary>Finance rule: a per-night amount times the nights (the multiplier), capped at the lodging rate. Prints under OTHERS.</summary>
    Lodging,

    /// <summary>Finance rule: verified by an Expense Verifier and/or a gas receipt. Prints under OTHERS.</summary>
    Gas,

    /// <summary>
    /// Finance rule: an emergency purchase for the issued vehicle (tire, battery, small repair); verified like Gas.
    /// Prints under OTHERS.
    /// </summary>
    VehicleEmergency,
}

/// <summary>
/// The upload document types the Finance rules check (built-in rows of Master data -> Document types, script 035).
/// A file uploaded without a type is a receipt; types the System Administrator adds are stored by code only.
/// </summary>
public enum AttachmentDocumentType
{
    Receipt,
    ActivityRequestForm,
    IsoAttendanceSheet,

    /// <summary>The official receipt for the food served; a Representation line needs it.</summary>
    FoodReceipt,

    /// <summary>The official receipt from the hotel or lodging; a Lodging line needs it.</summary>
    LodgingReceipt,

    /// <summary>The gas station receipt; a Gas line needs it when the Finance rules verify Gas by document.</summary>
    GasReceipt,

    /// <summary>The receipt for an emergency purchase for the issued vehicle; needed when the rules verify it by document.</summary>
    VehiclePurchaseReceipt,

    /// <summary>The company's ISO Job Order (JO) form (R42); a vehicle emergency purchase needs it as well as the receipt.</summary>
    JobOrder,
}

/// <summary>How an ISO attendance sheet upload was matched to the Demo form code (e.g. R94).</summary>
public enum FormCodeCheck
{
    /// <summary>The code was found in the PDF's text.</summary>
    Found,

    /// <summary>A photo, a scan or a PDF without the code: the employee confirmed it is the form.</summary>
    Confirmed,
}

/// <summary>How a scope assignment selects the employees a signatory signs for (RBAC v0.6 section 4).</summary>
public enum ScopeAssignmentType
{
    /// <summary>Everyone in the department.</summary>
    Department,

    /// <summary>The named members only, regardless of department.</summary>
    Individual,

    /// <summary>Everyone in the department except the named members.</summary>
    Exclusion,
}

/// <summary>How a rate profile line's amount is applied (RBAC v0.6 section 5).</summary>
public enum RateType
{
    FixedPerDay,
    PerKm,
    CapPerTransaction,
    ActualWithCeiling,
}

/// <summary>Who a rate profile assignment targets. Resolution order: Individual, Grade, Department, Company.</summary>
public enum RateTargetType
{
    Individual,
    Grade,
    Department,
    Company,
}
