using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media;
using static PictureFrame.MaterialsWindow;

namespace PictureFrame;

public partial class PrintFinanceWindow : Window
{
    private readonly PrintFinance? saved;
    private readonly bool selling, sold, needsReview;
    private PrintFinance? draft;
    private readonly DateOnly latestDate;
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");

    public PrintFinanceWindow() : this(GalleryPrint.Samples[0],
        new CopyState(Place.Gallery, Claim.None, Inspection.Pending), [], false) { }

    public PrintFinanceWindow(GalleryPrint print, CopyState copy, CopyEvent[] events, bool selling)
    {
        InitializeComponent();
        this.selling = selling;
        sold = copy.Commitment == Claim.Sold;
        saved = copy.Figures;
        latestDate = DateOnly.FromDateTime(events.LastOrDefault(e => e.Action == CopyAction.Sell)
            ?.RecordedAt.LocalDateTime ?? DateTime.Today);
        Acquired.Text = saved?.Acquired?.ToString("yyyy-MM-dd", Us);
        Heading.Text = $"Invented Sky    /    {print.Fraction}    ·    {print.Key.Label}    ·    {copy.Availability}";
        if (Collector.Find(copy.CollectorId) is Collector holder)
            Heading.Text += $"   ·   {holder.Alias}";
        Source.Text = "Enter cumulative totals, including rework. Saving keeps earlier versions.";
        PriceRow.IsVisible = selling || sold;
        FormatRow.IsVisible = PriceRow.IsVisible;
        FormatChoice.IsEnabled = copy.Frame == null;
        FormatChoice.SelectedIndex = (int)(copy.Frame == null ? saved?.Format ?? SaleFormat.Unknown : SaleFormat.Framed);
        FormatChoice.SelectionChanged += (_, _) => Preview();
        SaveFigures.Content = selling ? "Confirm practice sale" : sold ? "Save revision" : "Save costs";
        Acquisition.Text = Amount(saved?.Acquisition ?? print.Acquisition);
        var newFrame = needsReview = copy.NeedsFrameCosts;
        Materials.Text = newFrame && saved == null ? "" : Amount(saved?.Materials ?? 0);
        Hours.Text = newFrame && saved == null ? "" : Amount(saved?.Hours ?? 0);
        Rate.Text = Amount(saved?.HourlyCost ?? 0);
        Other.Text = Amount(saved?.Other ?? 0);
        if (newFrame && saved != null)
            Source.Text = "Costs predate this order. Include the new materials and labor in the totals.";
        if (saved?.Sale is decimal price) Price.Text = Amount(price);
        UseEstimate.IsVisible = copy.Frame != null;
        if (copy.Frame is GalleryFrame frame)
        {
            Estimate.Text = $"{print.Order} · Material estimate {Usd(frame.Materials)}. Check usage before saving. Copying replaces the materials field.";
            UseEstimate.Click += (_, _) => { Materials.Text = Amount(frame.Materials); Preview(); };
        }
        else Estimate.Text = "No gallery framing order. Enter zero for any cost that does not apply.";
        foreach (var field in new[] { Acquisition, Materials, Hours, Rate, Other, Price, Acquired })
            field.TextChanged += (_, _) => Preview();
        Dismiss.Click += (_, _) => Close();
        SaveFigures.Click += (_, _) =>
        {
            Preview();
            if (SaveFigures.IsEnabled && draft != null) Close(draft);
        };
        DrawHistory(events);
        Preview();
    }

    private static string Amount(decimal n) => n.ToString("0.00", Us);

    private static bool Number(TextBox field, out decimal value) =>
        decimal.TryParse(field.Text?.Trim(), NumberStyles.AllowDecimalPoint, Us, out value) &&
        OrderCheck.ValidMoney(value);

    private void Preview()
    {
        draft = null;
        SaveFigures.IsEnabled = false;
        Mode.Text = selling ? "SALE PREVIEW" : sold ? "SOLD   /   DIRECT PROFIT" : "COST REVIEW";
        Result.Text = "Check amounts";
        Result.Foreground = Brush.Parse("#884712");
        MarginLine.Text = Breakdown.Text = Total.Text = "";
        Notice.Text = "Enter each amount, including zeros, with up to two decimal places.";
        if (!Number(Acquisition, out var buy) || !Number(Materials, out var mat) ||
            !Number(Hours, out var hours) || !Number(Rate, out var rate) || !Number(Other, out var extra)) return;
        if (hours > 999 || (hours > 0 && rate == 0))
        {
            Notice.Text = hours > 999 ? "Enter up to 999 labor hours." : "Enter the internal cost per labor hour.";
            return;
        }
        decimal? sale = PriceRow.IsVisible && Number(Price, out var n) ? n : null;
        DateOnly? acquired = null;
        if (!string.IsNullOrWhiteSpace(Acquired.Text))
        {
            if (!DateOnly.TryParseExact(Acquired.Text.Trim(), "yyyy-MM-dd", Us, DateTimeStyles.None, out var date)
                || date > latestDate)
            {
                Notice.Text = $"Enter YYYY-MM-DD through {latestDate:yyyy-MM-dd}, or leave the date blank.";
                return;
            }
            acquired = date;
        }
        draft = new(buy, mat, hours, rate, extra, sale)
        {
            Acquired = acquired,
            Format = sale == null ? SaleFormat.Unknown : (SaleFormat)FormatChoice.SelectedIndex
        };
        Breakdown.Text = $"Acquisition     {Usd(buy)}\nMaterials        {Usd(mat)}\nLabor               {Usd(draft.Labor)}\nOther               {Usd(extra)}";
        Total.Text = $"Direct cost   {Usd(draft.Cost)}";
        if (PriceRow.IsVisible && sale == null)
        {
            Result.Text = "Enter sale price";
            Notice.Text = "Enter a pretax sale price. A missing price is unknown.";
            return;
        }
        var changed = draft != saved || needsReview;
        Mode.Text = selling ? "SALE PREVIEW" : sold ? changed ? "REVISION PREVIEW" : "RECORDED SALE" :
            changed ? "COST PREVIEW" : "RECORDED COSTS";
        Result.Foreground = Brush.Parse(draft.Profit < 0 ? "#923A24" : "#125746");
        Result.Text = draft.Profit is decimal profit
            ? $"{(profit < 0 ? "Direct loss" : "Direct profit")}  {Usd(Math.Abs(profit))}" : "Awaiting sale";
        MarginLine.Text = sale.HasValue ? $"Sale {Usd(sale.Value)}   ·   " +
            (draft.Margin is decimal m ? $"Margin {m.ToString("0.0", Us)}%" : "Margin unavailable at $0")
            : "Profit appears once this copy sells.";
        Notice.Text = selling ? "Confirming hands this copy to the holder. No payment is taken." :
            !changed ? "These amounts are saved." : "Review the totals before saving. Earlier amounts remain in history.";
        SaveFigures.IsEnabled = changed && draft.Valid;
    }

    private void DrawHistory(CopyEvent[] events)
    {
        for (int i = 0; i < events.Length; i++)
        {
            var e = events[i];
            var prior = i + 1 < events.Length ? events[i + 1].After.Figures : null;
            var f = e.After.Figures;
            string? title = e.Action switch
            {
                CopyAction.StartFrame => $"Framing estimate · {Usd(e.After.Frame!.Materials)} materials",
                CopyAction.BuyerReturn => prior?.Sale is decimal p ? $"Full return · Reversed {Usd(p)}" : "Return · Prior price unknown",
                CopyAction.Sell => f == null ? "Earlier sale · Price unknown" : $"Sold for {Usd(f.Sale!.Value)}",
                CopyAction.RecordFigures => f!.Sale != null ? $"Sale revised · {Usd(f.Sale.Value)}" :
                    prior == null ? "Costs recorded" : "Costs revised",
                _ => null
            };
            if (title == null) continue;
            string line = $"{e.RecordedAt.LocalDateTime:MMM d, yyyy  HH:mm:ss}    ·    {title}";
            if (f != null && e.Action != CopyAction.StartFrame)
            {
                line += $"    ·    Cost {Usd(f.Cost)}";
                if (f.Profit is decimal profit) line += profit < 0 ? $"    ·    Direct loss {Usd(-profit)}" : $"    ·    Direct profit {Usd(profit)}";
                line += $"\nPrint {Usd(f.Acquisition)}   /   Materials {Usd(f.Materials)}   /   Labor {f.Hours:0.##} h × {Usd(f.HourlyCost)} = {Usd(f.Labor)}   /   Other {Usd(f.Other)}";
            }
            if (f?.Sale != null) line += $"   ·   {(e.After.Frame == null ? f.Format : SaleFormat.Framed)}";
            if (f?.Acquired is DateOnly date) line += $"   ·   Acquired {date:yyyy-MM-dd}";
            Entries.Children.Add(new Border { Padding = new(12, 9), Background = Brushes.White,
                Child = new TextBlock { Text = line, TextWrapping = TextWrapping.Wrap, LineHeight = 21 } });
        }
        if (Entries.Children.Count == 0)
            Entries.Children.Add(new TextBlock { Text = "No amounts saved for this copy yet." });
    }
}
