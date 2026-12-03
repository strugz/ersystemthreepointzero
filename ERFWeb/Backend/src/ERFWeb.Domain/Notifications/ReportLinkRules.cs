namespace ERFWeb.Domain.Notifications;

/// <summary>
/// The link a report email carries. It points at the SPA's <c>/open/{id}</c> page, which sends the
/// claimant to their report and a signatory, Finance or Expense Verifier to the review page, so one
/// email to all of them carries one link. Sign-in and report access are checked there, never by the link.
/// </summary>
public static class ReportLinkRules
{
    public const string OpenPath = "open";

    /// <summary>
    /// The report's link under <paramref name="appUrl"/> (the SPA address), or null when no usable address
    /// is set: it must be absolute https (http only for a loopback test host), without a query, fragment
    /// or login. A path such as <c>https://host/erfweb</c> is kept.
    /// </summary>
    public static string? OpenUrl(string? appUrl, Guid reportId) =>
        reportId == Guid.Empty || AppRoot(appUrl) is not { } root ? null : $"{root}/{OpenPath}/{reportId:D}";

    /// <summary>The SPA address without a trailing slash, or null when it is not usable (rules as for <see cref="OpenUrl"/>).</summary>
    public static string? AppRoot(string? appUrl)
    {
        if (!Uri.TryCreate(appUrl?.Trim(), UriKind.Absolute, out var root)
            || !(root.Scheme == Uri.UriSchemeHttps || (root.Scheme == Uri.UriSchemeHttp && root.IsLoopback))
            || root.Query.Length > 0
            || root.Fragment.Length > 0
            || root.UserInfo.Length > 0)
        {
            return null;
        }

        return root.GetLeftPart(UriPartial.Path).TrimEnd('/');
    }
}
