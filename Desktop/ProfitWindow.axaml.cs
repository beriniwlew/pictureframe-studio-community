using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using static PictureFrame.MaterialsWindow;

namespace PictureFrame;

public partial class ProfitWindow : Window
{
    private readonly ProfitReport saved;
    private bool example;
    private ProfitReport report;
    private static readonly IBrush Green = Brush.Parse("#106250"), Red = Brush.Parse("#943F26");

    public ProfitWindow() : this(new CopyLedger(GalleryPrint.Samples.Select(p => p.Key))) { }

    public ProfitWindow(CopyLedger snapshot)
    {
        InitializeComponent();
        saved = report = new(snapshot.Prints.Select(p => ProfitRow.From(p, snapshot)),
            DateOnly.FromDateTime(DateTime.Today));
        Done.Click += (_, _) => Close();
        Switch.Click += (_, _) =>
        {
            example = !example;
            report = example ? ProfitReport.Example() : saved;
            ShowReport();
        };
        Group.SelectedIndex = 0;
        Group.SelectionChanged += (_, _) => ShowGroups();
        ShowReport();
    }

    private static string Percent(decimal? value) => value == null ? "—" : $"{value:0.0}%";
    private static string Money(decimal? value) => value is decimal n ? n < 0 ? "−" + Usd(-n) : Usd(n) : "—";
    private static string SoldValue(ProfitSummary s, decimal value) =>
        s.Sold > 0 && s.Priced == 0 ? "—" : Money(value);

    private void ShowReport()
    {
        var total = report.Total;
        Scope.Text = (example ? "SEPARATE EXAMPLE   /   3 ARTISTS" : "SAVED PRACTICE   /   INVENTED SKY") +
            $"   ·   {report.Day:MMM d, yyyy}   ·   USD";
        Switch.Content = example ? "Back to saved copies" : "Explore 3 artists";
        Sales.Text = SoldValue(total, total.Revenue);
        Costs.Text = SoldValue(total, total.SoldCosts);
        Profit.Text = SoldValue(total, total.Profit);
        Profit.Foreground = total.Profit < 0 ? Red : Green;
        Coverage.Text = $"{total.Priced} of {total.Sold} sold copies priced";
        MarginText.Text = total.Margin == null ? "Margin unavailable" : $"{Percent(total.Margin)} overall margin";
        Stock.Text = total.Unsold > 0 && total.Costed == 0 ? "—" : Money(total.StockCost);
        StockCoverage.Text = $"{total.Costed} of {total.Unsold} unsold copies costed";
        Caution.IsVisible = total.Sold != total.Priced || total.Unsold != total.Costed;
        Caution.Text = "Partial totals. Missing prices and unconfirmed costs are excluded. Open a copy to review its figures.";
        ShowGroups();
        Aging.Text = "Unsold first. Days run from acquisition to the report date or current sale, including time away." +
            (example ? "" : " Select a print to open its financial history.");
        Lines.Children.Clear();
        const string columns = "1.55*,1.5*,1.5*,0.65*,1*,1*,1*";
        Row(Lines, columns, true, null, "Copy", "Artwork", "Status", "Days", "Cost", "Sale", "Profit");
        foreach (var row in report.Copies)
        {
            var key = row.Key;
            var line = Row(Lines, columns, false, row.Figures?.Profit,
                $"{row.Fraction} · {key.Label}", row.Work, row.Sold ? $"Sold · {row.Presentation}" : row.Status, row.Days(report.Day)?.ToString() ?? "—",
                Money(row.Figures?.Cost), Money(row.Figures?.Sale), Money(row.Figures?.Profit));
            if (!example)
            {
                var text = (TextBlock)line.Children[0];
                line.Children.Remove(text);
                var drill = new Button { Content = text.Text, Foreground = Green, Padding = new Thickness(4, 2) };
                drill.Click += (_, _) => Close(key);
                line.Children.Add(drill);
            }
        }
    }

    private void ShowGroups()
    {
        if (Group.SelectedIndex < 0) return;
        var view = (ProfitView)Group.SelectedIndex;
        var edition = view == ProfitView.Edition;
        Groups.Children.Clear();
        const string columns = "2.6*,1*,1.1*,1.1*,1.1*,1*,1.2*";
        Row(Groups, columns, true, null, view switch {
            ProfitView.Artist => "Artist", ProfitView.Edition => "Edition", _ => "Framing" },
            "Priced / sold", "Sales", "Cost", "Profit", "Margin", edition ? "Avg. days" : "Profit / sale");
        foreach (var s in report.Groups(view))
        {
            Row(Groups, columns, false, s.Profit, s.Name, $"{s.Priced} / {s.Sold}",
                SoldValue(s, s.Revenue), SoldValue(s, s.SoldCosts), SoldValue(s, s.Profit), Percent(s.Margin),
                edition ? s.AverageDays == null ? "—" : $"{s.AverageDays:0.#} ({s.Dated})" : Money(s.AverageProfit));
        }
        Explanation.Text = view switch
        {
            ProfitView.Edition => "Fastest average first. Parentheses count dated sales. Missing acquisition dates are excluded.",
            ProfitView.Presentation => report.Total.Sold == 0 ? "Record a sale to compare framed and unframed prints." :
                "Sold copies only. Profit per sale includes the print. The difference cannot establish what framing alone earned.",
            _ => "Highest recorded direct profit first. Margin divides combined profit by combined pretax sales."
        };
    }

    private static Grid Row(StackPanel panel, string widths, bool header, decimal? profit, params string[] cells)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(widths), ColumnSpacing = 8,
            Background = header ? Brush.Parse("#EAF0EE") : panel.Children.Count % 2 == 0
                ? Brush.Parse("#F6F8F7") : Brushes.White };
        for (int i = 0; i < cells.Length; i++)
        {
            var cell = new TextBlock { Text = cells[i], FontSize = header ? 12 : 13,
                Margin = new Thickness(4, 6), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                FontWeight = header || i == 0 ? FontWeight.SemiBold : FontWeight.Normal,
                TextAlignment = i >= (panel.Name == "Lines" ? 3 : 1) ? TextAlignment.Right : TextAlignment.Left };
            if (profit < 0 && (cells[i].StartsWith('−') || cells[i].StartsWith('-'))) cell.Foreground = Red;
            Grid.SetColumn(cell, i);
            grid.Children.Add(cell);
        }
        panel.Children.Add(grid);
        return grid;
    }
}
