using ERFWeb.Domain.Expenses;

namespace ERFWeb.Domain.Reporting;

/// <summary>
/// Turns sorted lines into printable rows and pages, computing each page's totals and the
/// running cash-advance reconciliation exactly as the legacy Crystal report does.
/// </summary>
public static class R47Layout
{
    // Grid geometry measured on the legacy Crystal printout (MARER08OCT2026), in points.

    /// <summary>Height of the detail area between the column headings and the page-totals row.</summary>
    public const float DefaultDetailHeight = 255f;

    /// <summary>A row whose texts all fit on one line.</summary>
    public const float SingleRowHeight = 13.3f;

    /// <summary>Line pitch of wrapped grid text; a wrapped row grows by this per extra line.</summary>
    public const float WrappedLineHeight = 8.2f;

    /// <summary>Printed height of a row whose tallest text wraps to <paramref name="lines"/> lines.</summary>
    public static float RowHeight(int lines) => R47GridMetrics.Standard.RowHeight(lines);

    /// <summary>
    /// Shortens the Work With text to initials: each name ("Jay C Abaoag", from the picker or a CRM
    /// activity's comma-separated list) becomes the first letter of each word ("JCA"), joined by "/".
    /// A one-word entry is kept as typed, since employees often enter initials already ("JSO").
    /// </summary>
    public static string WorkWithInitials(string? workWith)
    {
        var names = WorkWithMealRules.Names(workWith)
            .Select(name =>
            {
                var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                return words.Length == 1
                    ? words[0]
                    : string.Concat(words.Select(w => w.FirstOrDefault(char.IsLetter)).Where(c => c != default).Select(char.ToUpperInvariant));
            })
            .Where(n => n.Length > 0);

        return string.Join("/", names);
    }

    /// <summary>
    /// Builds grid rows: a group header whenever the (date, location, work-with) key changes,
    /// with the date printed only on the first group of each date; then one detail row per line. A line whose
    /// header would be blank joins the group above when the date is the same.
    /// A line whose fare legs split its total prints one detail row per leg instead, each with its fare;
    /// otherwise the line's row is followed by one text row per leg (<see cref="R47FareLegs"/>).
    /// Each row carries its estimated printed line count and height so pagination can fill pages by height;
    /// <paramref name="metrics"/> are the R47 design's (column widths and grid type size), standard when null.
    /// </summary>
    public static IReadOnlyList<R47Row> BuildRows(IEnumerable<R47Line> lines, R47GridMetrics? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        metrics ??= R47GridMetrics.Standard;

        var rows = new List<R47Row>();
        DateOnly? lastDate = null;
        string? lastKey = null;

        foreach (var line in lines.OrderBy(l => l.SortOrder))
        {
            // The header is the location, then "Work w/:" and the Work With people as initials
            // (the legacy "RLN/JSO" form) so full names never print on the R47.
            var location = R47Bucketing.LocationText(line);
            var workWith = WorkWithInitials(line.WorkWith);
            var headerText = workWith.Length == 0 ? location : $"{location} Work w/: {workWith}";
            var key = $"{line.TransactionDate:O}|{headerText}";

            // A line with no location or Work With stays in the group above on the same date; its own header
            // would be an empty row that only uses up the page.
            if (string.IsNullOrWhiteSpace(headerText) && line.TransactionDate == lastDate)
            {
                key = lastKey;
            }

            if (key != lastKey)
            {
                var showDate = line.TransactionDate != lastDate;
                var headerLines = R47TextMetrics.LineCount(headerText, metrics.ParticularsCapacity);
                rows.Add(new R47GroupHeaderRow(line.TransactionDate, showDate, headerText, headerLines) { Height = metrics.RowHeight(headerLines) });
                lastKey = key;
                lastDate = line.TransactionDate;
            }

            var legs = line.FareLegs ?? [];
            if (R47FareLegs.SplitsTotal(line))
            {
                for (var k = 0; k < legs.Count; k++)
                {
                    var leg = legs[k];
                    rows.Add(Detail(R47FareLegs.Text(leg, withFare: false), leg.InvoiceOrNo ?? (k == 0 ? line.InvoiceOrNo : null),
                        R47Bucketing.Bucket(line with { TotalAmount = leg.Fare }), metrics));
                }

                continue;
            }

            rows.Add(Detail(line.Particulars, line.InvoiceOrNo, R47Bucketing.Bucket(line), metrics));
            foreach (var leg in legs)
            {
                var text = R47FareLegs.Text(leg);
                if (text.Length == 0 && string.IsNullOrWhiteSpace(leg.InvoiceOrNo))
                {
                    continue;
                }

                var legLines = Math.Max(
                    R47TextMetrics.LineCount(text, metrics.ParticularsCapacity),
                    R47TextMetrics.LineCount(leg.InvoiceOrNo, metrics.InvoiceCapacity));
                rows.Add(new R47FareLegRow(text, legLines, leg.InvoiceOrNo) { Height = metrics.RowHeight(legLines) });
            }
        }

        return rows;
    }

    private static R47DetailRow Detail(string particulars, string? invoiceOrNo, R47Buckets buckets, R47GridMetrics metrics)
    {
        var lines = Math.Max(
            R47TextMetrics.LineCount(particulars, metrics.ParticularsCapacity),
            R47TextMetrics.LineCount(invoiceOrNo, metrics.InvoiceCapacity));
        return new R47DetailRow(particulars, invoiceOrNo, buckets, lines) { Height = metrics.RowHeight(lines) };
    }

    /// <summary>
    /// Fills pages by height the way Crystal does:
    /// <list type="bullet">
    /// <item>a page holds <paramref name="detailHeight"/> points of rows; a wrapped row is taller (<see cref="RowHeight"/>);</item>
    /// <item>a group header is never orphaned — if the header plus its first detail do not fit, the
    /// whole group starts on the next page;</item>
    /// <item>when a group is split across pages, its header (with the date) is repeated at the top of
    /// the continuation page;</item>
    /// <item>the first group on every page shows its date.</item>
    /// </list>
    /// Per page: carried = cashAdvance − Σ(prior pages' grand totals); lessExpense = this page's
    /// grand total; balanceDue = carried − lessExpense. A report with no lines still yields one page.
    /// </summary>
    public static IReadOnlyList<R47Page> Paginate(IReadOnlyList<R47Row> rows, decimal cashAdvanceAmount, float detailHeight = DefaultDetailHeight)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (detailHeight < SingleRowHeight)
        {
            throw new ArgumentOutOfRangeException(nameof(detailHeight));
        }

        var pages = new List<R47Page>();
        var current = new List<R47Row>();
        var used = 0f;
        var priorExpenses = 0m;
        R47GroupHeaderRow? openGroup = null;

        // Heights are sums of fractional points; the tolerance keeps an exactly-full page from spilling.
        bool Fits(float height) => used + height <= detailHeight + 0.01f;

        void Flush()
        {
            var totals = current.OfType<R47DetailRow>().Aggregate(R47Buckets.Zero, (acc, r) => acc.Add(r.Buckets));
            var carried = cashAdvanceAmount - priorExpenses;
            var less = totals.GrandTotal;
            pages.Add(new R47Page(pages.Count + 1, current, totals, new R47Reconciliation(carried, less, carried - less), used));
            priorExpenses += less;
            current = [];
            used = 0;
        }

        for (var i = 0; i < rows.Count; i++)
        {
            switch (rows[i])
            {
                case R47GroupHeaderRow header:
                    {
                        openGroup = header;
                        var firstDetail = i + 1 < rows.Count && rows[i + 1] is R47DetailRow d ? d.Height : 0f;
                        if (used > 0 && !Fits(header.Height + firstDetail))
                        {
                            Flush();
                        }

                        current.Add(current.Count == 0 ? header with { ShowDate = true } : header);
                        used += header.Height;
                        break;
                    }

                case R47DetailRow or R47FareLegRow:
                    {
                        var detail = rows[i];
                        if (used > 0 && !Fits(detail.Height))
                        {
                            Flush();
                            if (openGroup is not null && Fits(openGroup.Height + detail.Height))
                            {
                                current.Add(openGroup with { ShowDate = true });
                                used += openGroup.Height;
                            }
                        }

                        current.Add(detail);
                        used += detail.Height;
                        break;
                    }
            }
        }

        Flush();
        return pages;
    }
}
