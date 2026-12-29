using System.Globalization;
using Avalonia.Controls;
using Avalonia.Automation;
using Avalonia.Layout;

namespace PictureFrame;

public partial class OrderWindow : Window
{
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");
    private static readonly string[] Labels = ["Moulding", "Mats combined", "V-groove", "Backing", "Mounting",
        "Glazing", "Corners", "Wall hardware", "Wire", "Fitting labor", "Wood labor", "Subtotal", "Tax", "Total"];
    private readonly List<TextBox> recorded = [], rates = [];
    private readonly List<TextBlock> quantities = [], amounts = [], differences = [];
    private readonly TextBox rail, waste, hours;
    private bool loading;

    public OrderWindow()
    {
        InitializeComponent();
        Grid Row(StackPanel parent, string columns, string title)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions(columns), ColumnSpacing = 5 };
            parent.Children.Add(row);
            Label(row, title);
            return row;
        }
        TextBox Input(Grid row, string label)
        {
            var box = new TextBox { MaxLength = 14, Padding = new(5, 4), Watermark = "—" };
            AutomationProperties.SetName(box, label);
            Grid.SetColumn(box, row.Children.Count);
            row.Children.Add(box);
            box.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) Refresh(); };
            return box;
        }
        void Measure(string label, params string[] fields)
        {
            var row = Row(Dimensions, "*,62,62,62", label);
            foreach (var field in fields) recorded.Add(Input(row, label + " " + field));
        }
        Measure("Art opening", "width", "height");
        Measure("Mat borders", "first", "second", "third");
        Measure("Glazing", "width", "height");
        Measure("Frame outside", "width", "height");
        Measure("Recorded feet", "length");
        const string columns = "*,82,64,74,80,86";
        var header = Row(Lines, columns, "Charge");
        foreach (var text in new[] { "Recorded", "Trial qty", "Rate", "Trial USD", "Difference" }) Label(header, text);
        foreach (var name in Labels)
        {
            var row = Row(Lines, columns, name);
            recorded.Add(Input(row, "Recorded " + name));
            if (rates.Count == 11) continue;
            quantities.Add(Label(row, ""));
            rates.Add(Input(row, name + " trial rate"));
            amounts.Add(Label(row, ""));
            differences.Add(Label(row, ""));
        }
        var settings = Row(Trial, "0,94,94,94", "");
        foreach (var label in new[] { "Trial rail (in)", "Waste %", "Labor hours" }) Label(settings, label);
        var values = Row(Trial, "0,94,94,94", "");
        rail = Input(values, "Trial rail width");
        waste = Input(values, "Trial waste percent");
        hours = Input(values, "Trial labor hours");
        Clear.Click += (_, _) => Reset();
        Example.Click += (_, _) =>
        {
            LoadCase("16 12 2 2.25 0 20.5 16.5 23.5 19.5 8\n120 40 0 10 15 35 0 5 0 100 0 325 20 345\nFictional oak · Ivory / Navy · Clear glass");
            rail.Text = "1.5";
            string[] examples = ["18", "20", "0", "10", "15", "35", "0", "5", "0", "50", "0"];
            for (int i = 0; i < examples.Length; i++) rates[i].Text = examples[i];
        };
        Import.Click += (_, _) => LoadCase(Paste.Text ?? "");
        Reset();
    }

    private static TextBlock Label(Grid row, string title)
    {
        var label = new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap, FontSize = 13 };
        Grid.SetColumn(label, row.Children.Count);
        row.Children.Add(label);
        return label;
    }

    private static decimal? Number(string? text) =>
        decimal.TryParse(text?.Trim(), NumberStyles.AllowDecimalPoint, Us, out var n) &&
        n is >= 0 and <= 999999.99m && n == decimal.Round(n, 6) ? n : null;

    private static OrderCheck? Read(decimal?[] n)
    {
        if (n.Length != 24 || n.Any(v => v == null)) return null;
        var x = n.Select(v => v!.Value).ToArray();
        int count = x[4] > 0 ? 3 : x[3] > 0 ? 2 : 1;
        var check = new OrderCheck(x[0], x[1], x[2..(2 + count)], x[5], x[6], x[7], x[8], x[9],
            x[10..21], x[21], x[22], x[23]);
        return check.Valid ? check : null;
    }

    private void LoadCase(string text)
    {
        var lines = text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var parts = lines.Select(line => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToArray();
        if (parts.Length is < 2 or > 3 || parts[0].Length != 10 || parts[1].Length != 14 ||
            parts.Take(2).SelectMany(p => p).Any(s => s.Length > 14) ||
            Read(parts[0].Concat(parts[1]).Select(Number).ToArray()) == null)
        {
            ImportError.Text = "Check the 10 measurements and 14 amounts. Existing inputs are unchanged.";
            return;
        }
        Reset(parts[0].Concat(parts[1]).ToArray(), lines.ElementAtOrDefault(2));
    }

    private void Reset(string[]? fields = null, string? notes = null)
    {
        loading = true;
        for (int i = 0; i < recorded.Count; i++) recorded[i].Text = fields?[i];
        foreach (var rate in rates) rate.Clear();
        Paste.Clear();
        ImportPanel.IsExpanded = false;
        Products.Text = notes;
        ImportError.Text = "";
        rail.Clear();
        waste.Text = "0";
        hours.Text = "2";
        loading = false;
        Refresh();
    }

    private void Refresh()
    {
        if (loading) return;
        var numbers = recorded.Select(box => Number(box.Text)).ToArray();
        foreach (int i in new[] { 3, 4 })
            if (string.IsNullOrWhiteSpace(recorded[i].Text)) numbers[i] = 0;
        var check = Read(numbers);
        foreach (var label in quantities.Concat(amounts).Concat(differences)) label.Text = "—";
        Review.Text = "";
        Geometry.Text = "Enter the measurements. Leave unused trailing mat borders blank.";
        Reconcile.Text = "Enter each line and the recorded totals to check the arithmetic.";
        Result.Text = "Waiting for valid measurements and charges. Use increasing mat borders under 6 inches.";
        if (check == null) return;

        static string Money(decimal n) => n.ToString("C2", Us);
        string railText = check.InferredRail is decimal r ? $"Inferred rail {r:0.####} in" : "Unequal rail widths";
        Geometry.Text = $"Mat blanks and glazing  {check.BlankWidth} × {check.BlankHeight} in\n" +
            (check.GlassMatches ? "Matches recorded glazing" : "Glazing differs from calculation") +
            $"\n{railText}\nOutside perimeter  {check.Perimeter / 12:0.####} ft\n" +
            $"Recorded less perimeter  {check.DifferenceInches:+0.####;-0.####;0} in";
        string Compare(decimal a, decimal b) => a == b ? "matches" : "difference " + Money(a - b);
        Reconcile.Text = $"Lines  {Money(check.Itemized)} · {Compare(check.Itemized, check.Subtotal)}\n" +
            $"With recorded tax  {Money(check.WithTax)} · {Compare(check.WithTax, check.Total)}";
        var trialRail = Number(rail.Text);
        var extra = Number(waste.Text);
        var time = Number(hours.Text);
        if (extra is null or > 100 || time is null or > 500 ||
            (!string.IsNullOrWhiteSpace(rail.Text) && (trialRail is null or <= 0 || trialRail + check.Borders[^1] >= FrameLayout.Margin)))
        {
            Result.Text = "Check trial rail and border (under 6 inches combined), waste (0–100%) and hours (0–500).";
            return;
        }
        decimal? feet = null;
        if (trialRail.HasValue)
        {
            var layout = check.Layout(trialRail.Value);
            feet = layout.Feet(extra.Value);
            Geometry.Text += $"\nTrial outside  {layout.OutsideWidth} × {layout.OutsideHeight} in\n" +
                (layout.OutsideWidth == check.OuterWidth && layout.OutsideHeight == check.OuterHeight
                    ? "Matches recorded outside" : "Outside dimensions differ");
        }
        var trial = new decimal?[rates.Count];
        for (int i = 0; i < rates.Count; i++)
        {
            decimal? qty = i switch { 0 => feet, 1 => check.Borders.Length, 9 => time, _ => 1 };
            quantities[i].Text = qty?.ToString("0.###", Us) + (i switch { 0 => " ft", 9 => " hr", _ => "" });
            var price = Number(rates[i].Text);
            if (price is null || !OrderCheck.ValidMoney(price.Value) || OrderCheck.Line(qty, price) is not decimal line)
            {
                if (!string.IsNullOrWhiteSpace(rates[i].Text) && (price == null || !OrderCheck.ValidMoney(price.Value)))
                    amounts[i].Text = "Check rate";
                continue;
            }
            amounts[i].Text = Money(line);
            trial[i] = line;
        }
        var comparison = check.CompareLines(trial);
        for (int i = 0; i < trial.Length; i++)
        {
            if (comparison.Deltas[i] is not decimal delta) continue;
            differences[i].Text = delta == 0 ? "Match" : (delta > 0 ? "+" : "−") + Money(Math.Abs(delta));
            differences[i].Foreground = Avalonia.Media.Brush.Parse(delta == 0 ? "#196E62" : "#903D29");
        }
        var largest = comparison.Largest;
        Review.Text = largest < 0
            ? (comparison.Known == 0 ? "Waiting for trial rates." : "All entered lines match.")
            : $"Differences on {comparison.Changed} of {comparison.Known} lines · Largest gap on {Labels[largest]} {differences[largest].Text}";
        if (comparison.Missing > 0)
        {
            var next = Array.FindIndex(trial, line => !line.HasValue);
            var prompt = feet == null ? "Enter a trial rail width." : $"Check the rate for {Labels[next]}.";
            Result.Text = $"Trial subtotal unavailable · {comparison.Missing} pending · {Money(comparison.Partial)} entered. {prompt}";
            return;
        }
        var verdict = comparison.Partial != check.Subtotal ? Compare(comparison.Partial, check.Subtotal)
            : comparison.Changed > 0 ? "Same subtotal, different charges" : "All charges match";
        Result.Text = $"Trial before tax  {Money(comparison.Partial)}     /     Recorded  {Money(check.Subtotal)}     /     {verdict}";
    }
}
