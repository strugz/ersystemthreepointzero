using System.Data.Common;
using ERFWeb.Application.Common;
using ERFWeb.Application.Features.MdmpiApp;
using ERFWeb.Domain.Expenses;
using ERFWeb.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ERFWeb.Infrastructure.MdmpiApp;

/// <summary><c>ConnectionStrings:MdmpiApp</c>: optional; without it the Collection part of the Field calendar says so.</summary>
public sealed class MdmpiAppOptions(string? connectionString)
{
    public string? ConnectionString { get; } = connectionString;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ConnectionString);
}

/// <summary>
/// The collector's Collection activity, read straight from mdmpi_app_db with the read-only erfweb_reader login.
/// The collector is matched ignoring case and the period as a text range (see <see cref="CollectionCalendarRules"/>),
/// which the (collector, date) indexes serve. Logs only the operation and exception type, never usernames or rows.
/// </summary>
public sealed class CollectionActivityDirectory(
    MdmpiAppDbContext mdmpi,
    ErfDbContext db,
    MdmpiAppOptions options,
    ILogger<CollectionActivityDirectory> logger) : ICollectionActivityDirectory
{
    private const int MaxCollectors = 200;

    public bool IsConfigured => options.IsConfigured;

    public Task<IReadOnlyList<CollectionActivityDto>> ListAsync(string collectorUsername, DateOnly from, DateOnly to, CancellationToken ct = default) =>
        ReadAsync("Collection activity", async () =>
        {
            var key = collectorUsername.Trim().ToLowerInvariant();
            var start = CollectionCalendarRules.RangeStart(from);
            var end = CollectionCalendarRules.RangeEnd(to);

            var engagements = await (
                from e in mdmpi.Engagements.AsNoTracking()
                where e.CollectorCode!.ToLower() == key
                    && string.Compare(e.EngagementDate, start) >= 0
                    && string.Compare(e.EngagementDate, end) < 0
                join cj in mdmpi.Clients.AsNoTracking() on e.ClientCode equals cj.ClientCode into cs
                from c in cs.DefaultIfEmpty()
                select new { e.EngagementId, e.EngagementDate, e.ActivityType, e.Status, e.PurposeOfVisit, e.AmountCollected, ClientName = c != null ? c.ClientName : null, Area = c != null ? c.Area : null })
                .ToListAsync(ct);

            var deposits = await (
                from d in mdmpi.Deposits.AsNoTracking()
                where d.CollectorCode!.ToLower() == key
                    && string.Compare(d.DepositDate, start) >= 0
                    && string.Compare(d.DepositDate, end) < 0
                join cj in mdmpi.Clients.AsNoTracking() on d.ClientCode equals cj.ClientCode into cs
                from c in cs.DefaultIfEmpty()
                select new { d.DepositId, d.DepositDate, d.BankName, d.TotalAmount, ClientName = c != null ? c.ClientName : null, Area = c != null ? c.Area : null })
                .ToListAsync(ct);

            var activities = await (
                from a in mdmpi.Activities.AsNoTracking()
                where a.CollectorCode!.ToLower() == key
                    && string.Compare(a.ActivityDate, start) >= 0
                    && string.Compare(a.ActivityDate, end) < 0
                join cj in mdmpi.Clients.AsNoTracking() on a.ClientCode equals cj.ClientCode into cs
                from c in cs.DefaultIfEmpty()
                select new { a.ActivityId, a.ActivityDate, a.ActivityType, ClientName = c != null ? c.ClientName : null, Area = c != null ? c.Area : null })
                .ToListAsync(ct);

            var entries = new List<CollectionActivityDto>();
            var unreadable = 0;
            void Add(string id, string kind, string? stored, string? type, string? status, string? subject, string? client, string? area, decimal? amount)
            {
                if (CollectionCalendarRules.TryParseLocal(stored) is not { } at)
                {
                    unreadable++;
                    return;
                }

                entries.Add(new CollectionActivityDto(
                    id, kind, DateOnly.FromDateTime(at.DateTime), CollectionCalendarRules.HasTime(stored) ? at : null,
                    type, status, subject, client, area, amount));
            }

            foreach (var e in engagements)
            {
                Add(CollectionCalendarRules.EngagementPrefix + e.EngagementId, "Engagement", e.EngagementDate, e.ActivityType, e.Status, e.PurposeOfVisit, e.ClientName, e.Area, e.AmountCollected);
            }

            foreach (var d in deposits)
            {
                Add(CollectionCalendarRules.DepositPrefix + d.DepositId, "Deposit", d.DepositDate, "Deposit", null, d.BankName, d.ClientName, d.Area, d.TotalAmount);
            }

            foreach (var a in activities)
            {
                Add(CollectionCalendarRules.ActivityPrefix + a.ActivityId, "Activity", a.ActivityDate, a.ActivityType, null, null, a.ClientName, a.Area, null);
            }

            if (unreadable > 0)
            {
                logger.LogWarning("Skipped {Count} MDMPI.App Collection rows with an unreadable date.", unreadable);
            }

            return (IReadOnlyList<CollectionActivityDto>)entries;
        }, ct);

    public Task<IReadOnlyList<MdmpiAppCollectorDto>> ListCollectorsAsync(CancellationToken ct = default) =>
        ReadAsync("Collection collectors", async () =>
        {
            // Every (code, name) with its latest date; combined per code, ignoring case, in memory (a handful of collectors).
            var seen = new List<(string Code, string? Name, string? Last)>();
            seen.AddRange((await mdmpi.Engagements.AsNoTracking()
                    .Where(e => e.CollectorCode != null && e.CollectorCode != "")
                    .GroupBy(e => new { e.CollectorCode, e.CollectorName })
                    .Select(g => new { g.Key.CollectorCode, g.Key.CollectorName, Last = g.Max(x => x.EngagementDate) })
                    .ToListAsync(ct))
                .Select(x => (x.CollectorCode!, x.CollectorName, x.Last)));
            seen.AddRange((await mdmpi.Deposits.AsNoTracking()
                    .Where(d => d.CollectorCode != null && d.CollectorCode != "")
                    .GroupBy(d => d.CollectorCode)
                    .Select(g => new { CollectorCode = g.Key, Last = g.Max(x => x.DepositDate) })
                    .ToListAsync(ct))
                .Select(x => (x.CollectorCode!, (string?)null, x.Last)));
            seen.AddRange((await mdmpi.Activities.AsNoTracking()
                    .Where(a => a.CollectorCode != null && a.CollectorCode != "")
                    .GroupBy(a => a.CollectorCode)
                    .Select(g => new { CollectorCode = g.Key, Last = g.Max(x => x.ActivityDate) })
                    .ToListAsync(ct))
                .Select(x => (x.CollectorCode!, (string?)null, x.Last)));

            var collectors = seen
                .GroupBy(s => s.Code.Trim().ToLowerInvariant())
                .Select(g =>
                {
                    var latest = g.OrderByDescending(s => s.Last, StringComparer.Ordinal).First();
                    var named = g.Where(s => !string.IsNullOrWhiteSpace(s.Name)).OrderByDescending(s => s.Last, StringComparer.Ordinal).FirstOrDefault();
                    var last = CollectionCalendarRules.TryParseLocal(latest.Last);
                    return new { Key = g.Key, Username = latest.Code.Trim(), Name = named.Name?.Trim(), LastActivityOn = last is { } at ? DateOnly.FromDateTime(at.DateTime) : (DateOnly?)null };
                })
                .OrderByDescending(c => c.LastActivityOn)
                .ThenBy(c => c.Username, StringComparer.OrdinalIgnoreCase)
                .Take(MaxCollectors)
                .ToList();

            var keys = collectors.Select(c => c.Key).ToList();
            var linked = (await db.Users.AsNoTracking()
                    .Where(u => u.MdmpiAppUsername != null && keys.Contains(u.MdmpiAppUsername.ToLower()))
                    .Select(u => new { u.MdmpiAppUsername, u.Username })
                    .ToListAsync(ct))
                .ToDictionary(u => u.MdmpiAppUsername!.ToLowerInvariant(), u => u.Username);

            return (IReadOnlyList<MdmpiAppCollectorDto>)collectors
                .Select(c => new MdmpiAppCollectorDto(c.Username, c.Name, c.LastActivityOn, linked.GetValueOrDefault(c.Key)))
                .ToList();
        }, ct);

    private async Task<T> ReadAsync<T>(string operation, Func<Task<T>> read, CancellationToken ct)
    {
        if (!options.IsConfigured)
        {
            throw new ServiceUnavailableException("MDMPI.App Collection activity is not configured.", "mdmpi_app_not_configured");
        }

        try
        {
            return await read();
        }
        catch (Exception ex) when ((ex is DbException or InvalidOperationException or TimeoutException) && !ct.IsCancellationRequested)
        {
            // Only the type: a database message can carry the server name or a value.
            logger.LogWarning("MDMPI.App's database did not answer {Operation} ({Error}).", operation, ex.GetType().Name);
            throw new ServiceUnavailableException("MDMPI.App Collection activity could not be read.", "mdmpi_app_unavailable");
        }
    }
}
