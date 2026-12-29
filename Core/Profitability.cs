namespace PictureFrame;

public enum ProfitView { Artist, Edition, Presentation }

public sealed record ProfitRow(CopyKey Key, string Artist, string Work, string Edition,
    string Fraction, string Presentation, string Status, bool Sold, PrintFinance? Figures,
    DateOnly? Acquired, DateOnly? SoldOn)
{
    public int? Days(DateOnly today)
    {
        var end = Sold ? SoldOn : today;
        return end is DateOnly until && Acquired is DateOnly start && until >= start && until <= today
            ? until.DayNumber - start.DayNumber : null;
    }

    public static ProfitRow From(GalleryPrint print, CopyLedger ledger)
    {
        var state = ledger.Read(print.Key);
        var sold = state.Commitment == Claim.Sold;
        var sale = sold ? ledger.History(print.Key).FirstOrDefault(e => e.Action == CopyAction.Sell) : null;
        var presentation = state.Frame != null ? "Framed" : state.Figures?.Format switch
        {
            SaleFormat.Framed => "Framed",
            SaleFormat.Unframed => "Unframed",
            _ => "Unknown"
        };
        return new(print.Key, "Eden Lake", "Invented Sky",
            print.Fraction.StartsWith("AP ", StringComparison.Ordinal) ? "Proofs" : "Numbered",
            print.Fraction, presentation, state.NeedsFrameCosts ? "Review frame costs" : state.Availability,
            sold, state.NeedsFrameCosts ? null : state.Figures, state.Figures?.Acquired,
            sale == null ? null : DateOnly.FromDateTime(sale.RecordedAt.LocalDateTime));
    }
}

public sealed record ProfitSummary(string Name, int Sold, int Priced, decimal Revenue, decimal SoldCosts,
    int Unsold, int Costed, decimal StockCost, int Dated, decimal? AverageDays)
{
    public decimal Profit => Revenue - SoldCosts;
    public decimal? Margin => Revenue > 0 ? decimal.Round(Profit * 100 / Revenue, 1, MidpointRounding.AwayFromZero) : null;
    public decimal? AverageProfit => Priced > 0 ? decimal.Round(Profit / Priced, 2, MidpointRounding.AwayFromZero) : null;

    public static ProfitSummary Sum(string name, IEnumerable<ProfitRow> rows, DateOnly today)
    {
        var sold = 0;
        var priced = 0;
        var unsold = 0;
        var costed = 0;
        var dated = 0;
        decimal revenue = 0, costs = 0, stock = 0, days = 0;
        foreach (var row in rows)
        {
            if (row.Sold)
            {
                sold++;
                if (row.Figures?.Sale is decimal amount)
                {
                    priced++;
                    revenue += amount;
                    costs += row.Figures.Cost;
                }
                if (row.Days(today) is int elapsed) { dated++; days += elapsed; }
            }
            else
            {
                unsold++;
                if (row.Figures != null) { costed++; stock += row.Figures.Cost; }
            }
        }
        return new(name, sold, priced, revenue, costs, unsold, costed, stock, dated,
            dated == 0 ? null : days / dated);
    }
}

public sealed class ProfitReport
{
    public ProfitRow[] Copies { get; }
    public DateOnly Day { get; }
    public ProfitSummary Total { get; }

    public ProfitReport(IEnumerable<ProfitRow> rows, DateOnly day)
    {
        Day = day;
        Copies = rows.OrderBy(r => r.Sold).ThenByDescending(r => r.Days(day)).ThenBy(r => r.Key.Label).ToArray();
        if (Copies.DistinctBy(r => r.Key).Count() != Copies.Length)
            throw new InvalidDataException("Duplicate physical copy.");
        Total = ProfitSummary.Sum("All", Copies, day);
    }

    public ProfitSummary[] Groups(ProfitView view)
    {
        var included = Copies.Where(r => view != ProfitView.Presentation || r.Sold);
        var groups = included.GroupBy(r => view switch
        {
            ProfitView.Artist => r.Artist,
            ProfitView.Edition => $"{r.Work} · {r.Edition} ({r.Artist})",
            ProfitView.Presentation => r.Presentation,
            _ => throw new ArgumentOutOfRangeException(nameof(view))
        }).Select(g => ProfitSummary.Sum(g.Key, g, Day));
        return view == ProfitView.Edition
            ? groups.OrderBy(g => g.AverageDays == null).ThenBy(g => g.AverageDays).ToArray()
            : groups.OrderByDescending(g => g.Priced > 0).ThenByDescending(g => g.Profit).ToArray();
    }

    // A self-contained comparison. Never write these figures to the practice journal.
    public static ProfitReport Example()
    {
        var day = new DateOnly(2026, 12, 29);
        ProfitRow Row(string label, string artist, string title, string fraction, int age, int? days,
            decimal buy, decimal materials, decimal hours, decimal? price)
        {
            var start = day.AddDays(-age);
            return new(new("Example", label), artist, title, "Numbered", fraction,
                materials > 0 ? "Framed" : "Unframed", price.HasValue ? "Sold" : "On hand",
                price.HasValue, new(buy, materials, hours, 25, 0, price), start, days.HasValue ? start.AddDays(days.Value) : null);
        }
        return new([
            Row("EX-01", "Eden Lake", "Invented Sky", "4/60", 190, 20, 80, 70, 2, 425),
            Row("EX-02", "Eden Lake", "Invented Sky", "5/60", 162, 40, 80, 0, 0, 180),
            Row("EX-03", "Eden Lake", "Invented Sky", "6/60", 127, null, 80, 0, 0, null),
            Row("EX-04", "Iris Vale", "West Pier", "11/40", 95, 9, 95, 85, 2, 385),
            Row("EX-05", "Iris Vale", "West Pier", "12/40", 65, 15, 95, 0, 0, 200),
            Row("EX-06", "Iris Vale", "West Pier", "13/40", 35, null, 95, 85, 2, null),
            Row("EX-07", "Milo Reed", "Winter Road", "1/25", 250, 82, 150, 120, 3, 320),
            Row("EX-08", "Milo Reed", "Winter Road", "2/25", 217, null, 150, 0, 0, null),
            Row("EX-09", "Milo Reed", "Winter Road", "3/25", 81, null, 150, 120, 3, null)
        ], day);
    }
}
