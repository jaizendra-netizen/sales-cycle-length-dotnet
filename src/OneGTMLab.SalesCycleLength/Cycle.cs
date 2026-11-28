using System.Globalization;

namespace OneGTMLab.SalesCycleLength;

/// <summary>One deal: when it was created, when it closed and how it ended.</summary>
public sealed record Deal(string Id, string Segment, DateOnly Created, DateOnly Closed, string Outcome)
{
    /// <summary>Closed date minus created date, in whole days.</summary>
    public int Days => Closed.DayNumber - Created.DayNumber;
}

/// <summary>Cycle length statistics for one segment (or for all deals).</summary>
public sealed record SegmentStats(string Segment, int Deals, double AverageDays, double MedianDays, int P75Days, int LongestDays);

public static class Cycle
{
    /// <summary>Parse CSV text with the columns deal_id, segment, created, closed, outcome (dates yyyy-mm-dd, outcome won or lost).</summary>
    public static List<Deal> ParseCsv(string text)
    {
        var lines = text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        if (lines.Count == 0) throw new ArgumentException("empty input");
        var head = lines[0].Split(',').Select(h => h.Trim()).ToList();
        int Idx(string n) { var i = head.IndexOf(n); if (i < 0) throw new ArgumentException($"missing column: {n}"); return i; }
        int di = Idx("deal_id"), si = Idx("segment"), ci = Idx("created"), xi = Idx("closed"), oi = Idx("outcome");
        int width = new[] { di, si, ci, xi, oi }.Max() + 1;
        var list = new List<Deal>();
        int row = 1;
        foreach (var l in lines.Skip(1))
        {
            row++;
            var f = l.Split(',').Select(x => x.Trim()).ToArray();
            if (f.Length < width) throw new ArgumentException($"row {row}: too few columns");
            var id = f[di];
            var created = ParseDate(f[ci], id, "created");
            var closed = ParseDate(f[xi], id, "closed");
            if (closed < created) throw new ArgumentException($"deal {id}: closed {f[xi]} is before created {f[ci]}");
            var outcome = f[oi].ToLowerInvariant();
            if (outcome != "won" && outcome != "lost") throw new ArgumentException($"deal {id}: outcome must be won or lost, got '{f[oi]}'");
            if (f[si].Length == 0) throw new ArgumentException($"deal {id}: empty segment");
            list.Add(new Deal(id, f[si], created, closed, outcome));
        }
        return list;
    }

    static DateOnly ParseDate(string s, string id, string field)
    {
        if (!DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            throw new ArgumentException($"deal {id}: bad {field} date '{s}' (use yyyy-mm-dd)");
        return d;
    }

    /// <summary>Statistics per segment (sorted by name) followed by an ALL row. outcome is won, lost or all.</summary>
    public static List<SegmentStats> Compute(IEnumerable<Deal> deals, string outcome = "won")
    {
        outcome = outcome.ToLowerInvariant();
        if (outcome != "won" && outcome != "lost" && outcome != "all")
            throw new ArgumentException($"outcome must be won, lost or all, got '{outcome}'");
        var kept = deals.Where(d => outcome == "all" || d.Outcome == outcome).ToList();
        if (kept.Count == 0) throw new ArgumentException($"no deals with outcome {outcome}");
        var rows = kept.GroupBy(d => d.Segment)
                       .OrderBy(g => g.Key, StringComparer.Ordinal)
                       .Select(g => Stats(g.Key, g.Select(d => d.Days)))
                       .ToList();
        rows.Add(Stats("ALL", kept.Select(d => d.Days)));
        return rows;
    }

    static SegmentStats Stats(string name, IEnumerable<int> days)
    {
        var s = days.OrderBy(x => x).ToArray();
        return new SegmentStats(name, s.Length, s.Average(), Median(s), Percentile(s, 75), s[^1]);
    }

    /// <summary>Median of a sorted array: middle value, or the mean of the two middle values.</summary>
    public static double Median(int[] sorted)
    {
        int n = sorted.Length;
        return n % 2 == 1 ? sorted[n / 2] : (sorted[n / 2 - 1] + sorted[n / 2]) / 2.0;
    }

    /// <summary>Nearest-rank percentile of a sorted array: the value at rank ceil(p/100 * n).</summary>
    public static int Percentile(int[] sorted, int p)
    {
        int rank = (int)Math.Ceiling(p / 100.0 * sorted.Length);
        return sorted[Math.Max(rank, 1) - 1];
    }

    public static string Format(IReadOnlyList<SegmentStats> rows)
    {
        string D(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);
        int w = Math.Max("segment".Length, rows.Max(r => r.Segment.Length));
        var sb = new System.Text.StringBuilder();
        sb.Append("segment".PadRight(w)).Append("  deals  avg days  median  p75  longest\n");
        foreach (var r in rows)
            sb.Append(r.Segment.PadRight(w)).Append("  ")
              .Append(r.Deals.ToString().PadLeft(5)).Append("  ")
              .Append(D(r.AverageDays).PadLeft(8)).Append("  ")
              .Append(D(r.MedianDays).PadLeft(6)).Append("  ")
              .Append(r.P75Days.ToString().PadLeft(3)).Append("  ")
              .Append(r.LongestDays.ToString().PadLeft(7)).Append('\n');
        return sb.ToString();
    }
}
