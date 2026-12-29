namespace PictureFrame;

// Each fictional session belongs to one work and one source. One print per paid order.
public sealed record Traffic(DateOnly Day, string Artist, string Work, string Source,
    string? Link, int Sessions, int Mobile, int Orders, decimal Sales, string? TaggedUrl = null);

public sealed record PerformanceTotals(int Sessions, int Mobile, int Orders, decimal Sales)
{
    public decimal? MobileShare => Sessions == 0 ? null : (decimal)Mobile / Sessions;
    public decimal? OrderRate => Sessions == 0 ? null : (decimal)Orders / Sessions;

    public static PerformanceTotals Sum(IEnumerable<Traffic> rows)
    {
        var sessions = 0;
        var mobile = 0;
        var orders = 0;
        decimal sales = 0;
        foreach (var row in rows)
        {
            sessions += row.Sessions;
            mobile += row.Mobile;
            orders += row.Orders;
            sales += row.Sales;
        }
        return new(sessions, mobile, orders, sales);
    }
}

public sealed class ArtistReport
{
    public DateOnly Start { get; }
    public Traffic[] Current { get; }
    public PerformanceTotals Total { get; }
    public PerformanceTotals Previous { get; }

    public ArtistReport(IEnumerable<Traffic> rows, string artist, DateOnly end, int days, string? source = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(days);
        Start = end.AddDays(1 - days);
        var priorStart = Start.AddDays(-days);
        var matches = rows.Where(r => r.Artist == artist && (source == null || r.Source == source)
            && r.Day >= priorStart && r.Day <= end).ToArray();
        Current = matches.Where(r => r.Day >= Start).ToArray();
        Total = PerformanceTotals.Sum(Current);
        Previous = PerformanceTotals.Sum(matches.Where(r => r.Day < Start));
    }
}
