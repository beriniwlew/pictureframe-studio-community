using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using static System.FormattableString;

namespace PictureFrame;

public partial class PerformanceWindow : Window
{
    private IReadOnlyList<Artwork> works = [];
    private Traffic[] traffic = [];

    public PerformanceWindow() : this(null) { }

    public PerformanceWindow(string? artist)
    {
        InitializeComponent();
        Campaigns.Click += async (_, _) => await new CampaignWindow(Artists.SelectedItem as string,
            Period.SelectedIndex == 0 ? 7 : 14).ShowDialog(this);
        Opened += async (_, _) =>
        {
            works = await new Demo().LoadAsync();
            traffic = PerformanceDemo.Generate(works).ToArray();
            var artists = works.Select(w => w.Artist).Distinct().ToArray();
            Artists.ItemsSource = artists;
            Artists.SelectedItem = artists.FirstOrDefault(a => a == artist) ?? artists[0];
            Period.ItemsSource = new[] { "Last 7 days", "Last 14 days" };
            Period.SelectedIndex = 0;
            Sources.ItemsSource = traffic.Select(t => t.Source).Distinct().Order().Prepend("All sources").ToArray();
            Sources.SelectedIndex = 0;
            foreach (var filter in new[] { Artists, Period, Sources })
                filter.SelectionChanged += (_, _) => Refresh();
            Refresh();
        };
    }

    private static TextBlock Label(string text, double size = 13, bool bold = false) =>
        new() { Text = text, FontSize = size, FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal,
            VerticalAlignment = VerticalAlignment.Center };

    private static string Money(decimal value) => Invariant($"${value:#,0.##}");
    private static string Share(decimal? value) => value is decimal n ? Invariant($"{n:0.0%}") : "—";

    private static void AddRow(Panel target, string widths, params Control[] cells)
    {
        var row = new Grid { ColumnDefinitions = new(widths), ColumnSpacing = 6 };
        for (int i = 0; i < cells.Length; i++)
        {
            Grid.SetColumn(cells[i], i);
            if (i >= 2) cells[i].HorizontalAlignment = HorizontalAlignment.Right;
            row.Children.Add(cells[i]);
        }
        target.Children.Add(row);
    }

    private void Metric(string title, string value, string previous)
    {
        var card = new Border { Classes = { "card" }, Child = new StackPanel { Spacing = 3,
            Children = { Label(title), Label(value, 25, true), Label("Prior   " + previous, 12) } } };
        Grid.SetColumn(card, Metrics.Children.Count);
        Metrics.Children.Add(card);
    }

    private void Refresh()
    {
        if (Artists.SelectedItem is not string artist) return;
        int days = Period.SelectedIndex == 0 ? 7 : 14;
        var end = PerformanceDemo.End;
        var report = new ArtistReport(traffic, artist, end, days,
            Sources.SelectedIndex > 0 ? Sources.SelectedItem as string : null);
        Dates.Text = Invariant($"{report.Start:MMM d} – {end:MMM d, yyyy}");
        Comparison.Text = Invariant($"Compared with {report.Start.AddDays(-days):MMM d} – {report.Start.AddDays(-1):MMM d}");
        var now = report.Total;
        var prior = report.Previous;
        Metrics.Children.Clear();
        Metric("Sessions", now.Sessions.ToString(), prior.Sessions.ToString());
        Metric("Mobile share", Share(now.MobileShare), Share(prior.MobileShare));
        Metric("Paid orders", now.Orders.ToString(), prior.Orders.ToString());
        Metric("Order rate", Share(now.OrderRate), Share(prior.OrderRate));
        Metric("Print sales", Money(now.Sales), Money(prior.Sales));
        DrawChart(report, days);

        Breakdown.Children.Clear();
        const string widths = "1.1*,1.2*,62,48,60";
        AddRow(Breakdown, widths, Label("Source", 12), Label("Tagged link", 12),
            Label("Sessions", 12), Label("Orders", 12), Label("Sales", 12));
        var groups = report.Current.GroupBy(r => (r.Source, r.Link))
            .Select(g => (g.Key, Stats: PerformanceTotals.Sum(g))).OrderByDescending(x => x.Stats.Sessions);
        foreach (var (key, stats) in groups)
            AddRow(Breakdown, widths, Label(key.Source), Label(key.Link ?? "Untagged"),
                Label(stats.Sessions.ToString()), Label(stats.Orders.ToString()), Label(Money(stats.Sales), 13, true));

        Prints.Children.Clear();
        foreach (var work in works.Where(w => w.Artist == artist))
        {
            var sales = PerformanceTotals.Sum(report.Current.Where(r => r.Work == work.Title));
            AddRow(Prints, "68,*,64", new Landscape(work.Palette) { Width = 68, Height = 44 },
                new StackPanel { Children = { Label(work.Title, 14, true),
                    Label(sales.Orders == 1 ? "1 print" : $"{sales.Orders} prints") } },
                Label(Money(sales.Sales), 15, true));
        }
    }

    private void DrawChart(ArtistReport report, int days)
    {
        Chart.Children.Clear();
        Chart.ColumnDefinitions.Clear();
        var daily = Enumerable.Range(0, days).Select(i => report.Start.AddDays(i))
            .Select(day => (Day: day, Count: report.Current.Where(r => r.Day == day).Sum(r => r.Sessions))).ToArray();
        int peak = daily.Max(d => d.Count);
        Peak.Text = peak == 0 ? "No sessions" : Invariant($"Peak   {peak} on {daily.First(d => d.Count == peak).Day:MMM d}");
        foreach (var (day, count) in daily)
        {
            Chart.ColumnDefinitions.Add(new ColumnDefinition());
            var bar = new Border { Height = 86.0 * count / Math.Max(1, peak), Width = 38,
                Background = Brush.Parse(count == peak ? "#196E62" : "#8EC4B7"), CornerRadius = new(4, 4, 0, 0) };
            var column = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Spacing = 4,
                HorizontalAlignment = HorizontalAlignment.Center,
                Children = { Label(count.ToString(), 13, true), bar, Label(Invariant($"{day:MMM d}"), 12) } };
            foreach (var item in column.Children) item.HorizontalAlignment = HorizontalAlignment.Center;
            Grid.SetColumn(column, Chart.Children.Count);
            Chart.Children.Add(column);
        }
    }
}
