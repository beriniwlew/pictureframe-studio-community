using System.Globalization;
using System.Text.Json;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace PictureFrame;

public partial class PricingWindow : Window
{
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");
    private readonly DraftFolder folder;
    private readonly List<(TextBox Box, string Label, Func<PricingRules, decimal> Get,
        Func<PricingRules, decimal, PricingRules> Set)> inputs = [];
    private PriceSheet sheet = new(0, PricingRules.Sample);
    private MaterialCost? materials;
    private PricingRules? proposed;
    private bool loading;

    public PricingWindow() : this(DraftFolder.Local()) { }

    public PricingWindow(DraftFolder folder, bool protectChanges = false)
    {
        InitializeComponent();
        this.folder = folder;
        if (protectChanges) UnsavedChanges.Protect(this, () => materials != null && proposed != sheet.Rules);
        Field(MarkupFields, "Moulding markup", "%", p => p.FrameMarkup, (p, n) => p with { FrameMarkup = n });
        Field(MarkupFields, "Matboard markup", "%", p => p.MatMarkup, (p, n) => p with { MatMarkup = n });
        Field(GlassFields, "Regular glass", "$", p => p.RegularGlass, (p, n) => p with { RegularGlass = n });
        Field(GlassFields, "UV glass", "$", p => p.UVGlass, (p, n) => p with { UVGlass = n });
        Field(GlassFields, "Museum-grade acrylic", "$", p => p.Acrylic, (p, n) => p with { Acrylic = n });
        Field(LaborFields, "Hourly charge", "$", p => p.Hourly, (p, n) => p with { Hourly = n });
        Field(LaborFields, "Default hours", "hr", p => p.DefaultHours, (p, n) => p with { DefaultHours = n });
        Field(ExtraFields, "Hanging hardware per frame", "$", p => p.Hardware, (p, n) => p with { Hardware = n });
        Field(ExtraFields, "Brass corners per set", "$", p => p.Corners, (p, n) => p with { Corners = n });
        Field(ExtraFields, "V-groove", "$", p => p.Groove, (p, n) => p with { Groove = n });
        Field(ExtraFields, "Each extra opening", "$", p => p.Opening, (p, n) => p with { Opening = n });
        Field(MountFields, "Standard with backing", "$", p => p.StandardMount, (p, n) => p with { StandardMount = n });
        Field(MountFields, "Museum with backing", "$", p => p.MuseumMount, (p, n) => p with { MuseumMount = n });
        Field(MountFields, "Each object (e.g. a coin)", "$", p => p.ObjectMount, (p, n) => p with { ObjectMount = n });
        Example.ItemsSource = new[] { "Double mat · UV glass", "Double mat · Regular glass", "Museum acrylic · All extras" };
        Example.SelectedIndex = 0;
        Example.SelectionChanged += (_, _) => Preview();
        Previous.Click += (_, _) =>
        {
            try
            {
                Load(folder.PricingRevision(sheet.Revision - 1).Rules);
                Status.Text = "Previewing previous rules. Save to make them current again.";
            }
            catch (Exception e) when (FileError(e)) { Status.Text = "Cannot read the previous rules."; }
        };
        Defaults.Click += (_, _) => Load(PricingRules.Sample);
        Revert.Click += (_, _) => Load(sheet.Rules);
        Save.Click += (_, _) => SaveChanges();
        try
        {
            sheet = folder.LatestPricing();
            materials = folder.LatestRates().Calculate(new FrameLayout(20, 14, 1.5m, 2.5m, 2),
                "Walnut", ["Ivory", "Brass"]);
            Load(sheet.Rules);
        }
        catch (Exception e) when (FileError(e))
        {
            Status.Text = "Cannot read local rules or materials. Check the practice files and reopen.";
            Save.IsEnabled = Defaults.IsEnabled = Revert.IsEnabled = Example.IsEnabled = false;
            foreach (var input in inputs) input.Box.IsEnabled = false;
        }
    }

    private static bool FileError(Exception e) =>
        e is IOException or InvalidDataException or JsonException or UnauthorizedAccessException;

    private void Field(StackPanel panel, string label, string unit,
        Func<PricingRules, decimal> get, Func<PricingRules, decimal, PricingRules> set)
    {
        var row = new Grid { ColumnDefinitions = new("*,28,94"), ColumnSpacing = 6 };
        var suffix = new TextBlock { Text = unit, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Right };
        var input = new TextBox { Padding = new(8, 4), TextAlignment = TextAlignment.Right };
        AutomationProperties.SetName(input, $"{label} ({unit})");
        Grid.SetColumn(suffix, 1);
        Grid.SetColumn(input, 2);
        row.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
        row.Children.Add(suffix);
        row.Children.Add(input);
        panel.Children.Add(row);
        inputs.Add((input, label, get, set));
        input.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty && !loading) Preview(); };
    }

    private void Load(PricingRules values)
    {
        loading = true;
        foreach (var input in inputs) input.Box.Text = input.Get(values).ToString("0.##", Us);
        loading = false;
        Previous.IsVisible = sheet.Revision > 0;
        VersionLabel.Text = sheet.Revision == 0 ? "Using original sample rates" : $"Saved pricing · Revision {sheet.Revision}";
        Preview();
    }

    private void Preview()
    {
        var rules = sheet.Rules;
        string? error = null;
        foreach (var input in inputs)
        {
            var valid = decimal.TryParse(input.Box.Text?.Trim(), NumberStyles.AllowDecimalPoint, Us, out var value) &&
                input.Set(sheet.Rules, value).Valid;
            if (valid) rules = input.Set(rules, value);
            else error ??= $"Check {input.Label}. Use USD 0–9999.99, markup 0–1000% or 0–12 hours in half hours.";
            input.Box.Background = valid ? Brushes.White : Brush.Parse("#FFE4DA");
        }
        proposed = error == null ? rules : null;
        var changes = inputs.Count(i => i.Get(sheet.Rules) != i.Get(rules));
        Save.IsEnabled = proposed != null && changes > 0;
        Revert.IsEnabled = changes > 0 || error != null;
        Status.Text = error ?? (changes == 0 ? "No unsaved changes." : $"Unsaved changes · {changes} of {inputs.Count} settings");
        var deluxe = Example.SelectedIndex == 2;
        var glass = deluxe ? Glazing.MuseumAcrylic : Example.SelectedIndex == 0 ? Glazing.UV : Glazing.Regular;
        Description.Text = "20 × 14 in opening · Walnut · Ivory and Brass · " +
            (deluxe ? "Museum mounting, corners, V-groove, one extra opening and one object." : "Standard mounting and hanging hardware.");
        CounterEstimate? Estimate(PricingRules? p) => materials == null || p == null ? null :
            CounterEstimate.Practice(materials, glass, deluxe, p.DefaultHours, deluxe, deluxe,
                deluxe ? 1 : 0, deluxe ? 1 : 0, p);
        var before = Estimate(sheet.Rules);
        var after = Estimate(proposed);
        Table.Children.Clear();
        Summary.Children.Clear();
        static string Money(decimal? n) => n?.ToString("C2", Us) ?? "—";
        void Row(string label, string left, string right, bool strong = false, bool total = false)
        {
            var row = new Grid { ColumnDefinitions = new("*,105,105"), ColumnSpacing = 6 };
            foreach (var text in new[] { label, left, right })
            {
                var column = row.Children.Count;
                var value = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap,
                    TextAlignment = column == 0 ? TextAlignment.Left : TextAlignment.Right,
                    FontWeight = strong ? FontWeight.SemiBold : FontWeight.Normal,
                    Foreground = column == 2 && left != right ? Brush.Parse("#196E62") : Brush.Parse("#14353C") };
                Grid.SetColumn(value, column);
                row.Children.Add(value);
            }
            (total ? Summary : Table).Children.Add(row);
        }
        Row("Retail group", "Current", "Proposed", true);
        Row("Frame", Money(before?.Frame), Money(after?.Frame));
        Row("Glazing", Money(before?.Glass), Money(after?.Glass));
        Row("Mats", Money(before?.Mats), Money(after?.Mats));
        Row("Labor", Money(before?.Labor), Money(after?.Labor));
        Row("Brass corners", Money(before?.BrassCorners), Money(after?.BrassCorners));
        Row("Extra openings and cuts", Money(before?.ExtraCuts), Money(after?.ExtraCuts));
        Row("Mounting", Money(before?.Mounting), Money(after?.Mounting));
        Row("Before tax", Money(before?.Total), Money(after?.Total), true, true);
        var delta = after?.Total - before?.Total;
        if (after == null) Save.IsEnabled = false;
        Difference.Text = delta == null ? "Preview unavailable. Check inputs and sample material costs." :
            delta == 0 ? "No price change for this example." :
            $"{Money(Math.Abs(delta.Value))} {(delta > 0 ? "higher" : "lower")} for this example";
    }

    private void SaveChanges()
    {
        if (proposed == null || proposed == sheet.Rules) return;
        try
        {
            sheet = folder.SavePricing(sheet.Revision, proposed);
            Load(sheet.Rules);
            Status.Text = "Saved locally. Start a new design or reopen a saved one to use these rules.";
        }
        catch (Exception e) when (FileError(e))
        {
            Status.Text = "Could not save. Check folder access and reopen pricing to review the latest rules.";
        }
    }
}
