namespace ERFWeb.Application.Features.MdmpiApp;

/// <summary>
/// One Collection entry a collector logged in MDMPI.App: a visit (<see cref="Kind"/> Engagement), a bank deposit
/// (Deposit) or a CWT pick-up or document routing (Activity). <see cref="At"/> is null when MDMPI.App stored a
/// date only.
/// </summary>
public sealed record CollectionActivityDto(
    string ActivityId,
    string Kind,
    DateOnly Date,
    DateTimeOffset? At,
    string? ActivityType,
    string? Status,
    string? Subject,
    string? ClientName,
    string? Area,
    decimal? Amount);

/// <summary>
/// A collector MDMPI.App has Collection activity for, for the user form's picker. <see cref="LinkedToUsername"/>
/// names the ERFWeb account already linked to it.
/// </summary>
public sealed record MdmpiAppCollectorDto(string Username, string? Name, DateOnly? LastActivityOn, string? LinkedToUsername);

/// <summary>A collector's own details from MDMPI.App's Firebase user record, to prefill the user form. Any may be null.</summary>
public sealed record MdmpiAppUserProfileDto(string? FullName, string? MobileNo, string? Email);

/// <summary>
/// Reads one user record (name, mobile, email) from MDMPI.App's Firestore <c>Users</c> collection with a read-only
/// service account (<c>MdmpiAppFirebase</c> settings). Null when no single record has that username; 503
/// (<c>mdmpi_app_firebase_not_configured</c> / <c>mdmpi_app_firebase_unavailable</c>) when Firestore cannot be read.
/// </summary>
public interface IMdmpiAppUserDirectory
{
    Task<MdmpiAppUserProfileDto?> GetAsync(string username, CancellationToken ct = default);
}

/// <summary>
/// Reads MDMPI.App's Collection tables in mdmpi_app_db (read-only login, <c>ConnectionStrings:MdmpiApp</c>).
/// Both calls answer 503 (<c>mdmpi_app_not_configured</c> / <c>mdmpi_app_unavailable</c>) when the database
/// cannot be read.
/// </summary>
public interface ICollectionActivityDirectory
{
    bool IsConfigured { get; }

    /// <summary>The collector's entries from <paramref name="from"/> to <paramref name="to"/>, matched ignoring case.</summary>
    Task<IReadOnlyList<CollectionActivityDto>> ListAsync(string collectorUsername, DateOnly from, DateOnly to, CancellationToken ct = default);

    /// <summary>Every collector with Collection activity, most recent first (at most 200).</summary>
    Task<IReadOnlyList<MdmpiAppCollectorDto>> ListCollectorsAsync(CancellationToken ct = default);
}
