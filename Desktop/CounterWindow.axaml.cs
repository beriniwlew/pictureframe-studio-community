using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace PictureFrame;

public partial class CounterWindow : Window
{
    private record MatSet(string Title, decimal Border, string[] Names)
    {
        public override string ToString() => Title;
    }

    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");
    private readonly FrameChoice.Sample[] profiles = FrameChoice.Samples.DistinctBy(s => s.Name).ToArray();
    private readonly Dictionary<string, IBrush> colors = [];
    private readonly Artwork? art;
    private MaterialRates? rates;
    private Bitmap? image;
    private FrameChoice.Sample? loaded;
    private bool resetting;
    private CustomerProfile? customer;

    private void ForCustomer(CustomerProfile? profile)
    {
        customer = profile;
        CustomerContext.IsVisible = profile != null;
        CustomerContext.Text = profile?.Caption;
    }

    public CounterWindow() : this(DraftFolder.Local()) { }

    public CounterWindow(DraftFolder folder, Artwork? art = null, bool protectChanges = false, CustomerProfile? profileForJob = null)
    {
        InitializeComponent();
        this.art = art;
        this.folder = folder;
        foreach (var profile in profiles)
        {
            colors.Add(profile.Mat.Replace(" mat", ""), Brush.Parse(profile.Outer));
            colors.Add(profile.Trim, Brush.Parse(profile.Inner));
        }
        Package.ItemsSource = new MatSet[] {
            new("No mat", 0, []),
            new("Single   ·   Ivory", 2, ["Ivory"]),
            new("Double   ·   Ivory / Brass", 2.5m, ["Ivory", "Brass"]),
            new("Double   ·   Linen / Graphite", 2.5m, ["Linen", "Graphite"]),
            new("Triple   ·   Navy / Brass / Ivory", 3, ["Navy", "Brass", "Ivory"]),
            new("Triple   ·   Graphite / Sand / Pearl", 3, ["Graphite", "Sand", "Pearl"])
        };
        Glass.ItemsSource = new[] { "Regular glass", "UV glass", "Museum-grade acrylic" };
        Mount.ItemsSource = new[] { "Standard mounting", "Museum mounting" };
        Hours.ItemsSource = Enumerable.Range(0, 25).Select(i => i / 2m).ToArray();
        Openings.ItemsSource = Enumerable.Range(0, 21).ToArray();
        Objects.ItemsSource = Enumerable.Range(0, 21).ToArray();
        Artwork.Child = new Viewbox { Stretch = Stretch.UniformToFill,
            Child = new Landscape(art?.Palette ?? 0) { Width = 480, Height = 240 } };
        Caption.Text = art == null ? "SAMPLE ARTWORK" : art.Title.ToUpperInvariant();
        foreach (var box in new[] { OpeningWidth, OpeningHeight })
        {
            box.GotFocus += (_, _) => box.SelectAll();
            box.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) Draw(); };
        }
        foreach (var picker in new[] { Profile, Package, Glass, Mount, Hours, Openings, Objects })
            picker.SelectionChanged += (_, _) => Draw();
        Groove.IsCheckedChanged += (_, _) => Draw();
        Corners.IsCheckedChanged += (_, _) => Draw();
        Extras.Expanded += (_, _) => Extras.BringIntoView();
        ShowGroups.Click += (_, _) => ToggleGroups(!Groups.IsVisible);
        SetupLibrary();
        if (protectChanges) UnsavedChanges.Protect(this, () => dirty);
        Reset.Click += async (_, _) =>
        {
            if (!protectChanges || !dirty || await UnsavedChanges.Discard(this)) Start();
        };
        Closed += (_, _) => image?.Dispose();
        Start();
        ForCustomer(profileForJob);
    }

    private void ToggleGroups(bool visible)
    {
        Groups.IsVisible = visible;
        ShowGroups.Content = visible ? "Back to preview" : "View work order";
    }

    private void Start()
    {
        ForCustomer(null);
        resetting = true;
        rules = ReadPricing();
        SetRates(ReadRates());
        original = null;
        OpeningWidth.Text = (art?.Width ?? 20).ToString(Us);
        OpeningHeight.Text = (art?.Height ?? 14).ToString(Us);
        Profile.SelectedIndex = Math.Max(0, Array.FindIndex(profiles, p => p.Name == art?.Frame));
        Package.SelectedIndex = 2;
        Glass.SelectedIndex = 1;
        Mount.SelectedIndex = 0;
        Hours.SelectedItem = rules?.DefaultHours ?? PricingRules.Sample.DefaultHours;
        Openings.SelectedIndex = Objects.SelectedIndex = 0;
        Groove.IsChecked = Corners.IsChecked = Extras.IsExpanded = false;
        ToggleGroups(false);
        resetting = false;
        Draw();
        dirty = false;
    }

    // Called only on a new guided window. No file import, automation or save.
    internal bool TrySetup(string? line)
    {
        if (line is null || line.Length > 160 || line.Any(char.IsControl)) return false;
        var fields = line.Split('|', StringSplitOptions.TrimEntries);
        if (fields.Length != 5 || CounterEstimate.Inches(fields[0]) is null ||
            CounterEstimate.Inches(fields[1]) is null) return false;
        var profile = Array.FindIndex(profiles, p => p.Name.Equals(fields[2], StringComparison.OrdinalIgnoreCase));
        string[] mats = ["None", "Ivory", "Ivory/Brass", "Linen/Graphite", "Navy/Brass/Ivory", "Graphite/Sand/Pearl"];
        string[] glazing = ["Regular", "UV", "Museum acrylic"];
        int mat = Array.FindIndex(mats, x => x.Equals(fields[3], StringComparison.OrdinalIgnoreCase));
        int glass = Array.FindIndex(glazing, x => x.Equals(fields[4], StringComparison.OrdinalIgnoreCase));
        if (profile < 0 || mat < 0 || glass < 0) return false;
        resetting = true;
        OpeningWidth.Text = fields[0];
        OpeningHeight.Text = fields[1];
        Profile.SelectedIndex = profile;
        Package.SelectedIndex = mat;
        Glass.SelectedIndex = glass;
        resetting = false;
        Draw();
        return true;
    }

    private void Draw()
    {
        if (resetting || Package.SelectedItem is not MatSet mats || Profile.SelectedIndex < 0 ||
            Hours.SelectedItem is not decimal hours || Glass.SelectedIndex < 0 || Mount.SelectedIndex < 0) return;
        dirty = true;
        Openings.IsEnabled = Groove.IsEnabled = mats.Names.Length > 0;
        if (!Openings.IsEnabled && Openings.SelectedIndex > 0) { Openings.SelectedIndex = 0; return; }
        int extra = Openings.SelectedIndex, objects = Objects.SelectedIndex;
        if (!Groove.IsEnabled && Groove.IsChecked == true) { Groove.IsChecked = false; return; }
        bool groove = Groove.IsChecked == true, corners = Corners.IsChecked == true;
        Included.Text = $"{Mount.SelectedItem} · {hours:0.#} hr labor · Backing and hanging hardware" +
            (groove ? " · V-groove" : "") + (corners ? " · Brass corners" : "") +
            (extra > 0 ? $" · Extra openings × {extra}" : "") + (objects > 0 ? $" · Object mounts × {objects}" : "");

        void Block(string reason)
        {
            UpdateSave(null);
            Total.Text = "—";
            Details.Text = reason;
            ToggleGroups(false);
            ShowGroups.IsVisible = false;
            OrderLines.Children.Clear();
        }

        if (CounterEstimate.Inches(OpeningWidth.Text) is not decimal width ||
            CounterEstimate.Inches(OpeningHeight.Text) is not decimal height)
        {
            Preview.IsVisible = false;
            Size.Text = "Check the opening size";
            Block("Enter 1–60 inches per side. Use decimals or fractions down to sixteenths.");
            return;
        }
        var profile = profiles[Profile.SelectedIndex];
        var layout = new FrameLayout(width, height, profile.Rail, mats.Border, mats.Names.Length);
        if (loaded != profile)
        {
            image?.Dispose();
            image = profile.Load();
            loaded = profile;
        }
        Stage.Width = (double)(width + 12) * 10;
        Stage.Height = (double)(height + 12) * 10;
        Surface.Set(image!, new FrameLayout(profile.Width, profile.Height, profile.Rail, profile.Border - profile.Rail, 2),
            layout, mats.Names.Select(name => colors[name]).ToArray(), groove, corners);
        Preview.IsVisible = true;
        Size.Text = $"Outside size  {layout.OutsideWidth:0.####} × {layout.OutsideHeight:0.####} in";
        Details.Text = $"{profile.Name}   ·   " + (mats.Border == 0 ? "No mat" : $"{mats.Border:0.#} in mat border") +
            $"   ·   {Glass.SelectedItem}";
        if (rules == null) { Block("Pricing rules unavailable. Check the saved pricing files."); return; }
        if (rates == null) { Block("Material list unavailable. Check the saved practice rates."); return; }
        var materials = rates.Calculate(layout, profile.Name, mats.Names);
        if (materials.Mats.Any(m => !m.Fits))
        {
            Block("This mat needs a larger sheet. Try a smaller border or another mat.");
            return;
        }
        var estimate = CounterEstimate.Practice(materials, (Glazing)Glass.SelectedIndex,
            Mount.SelectedIndex == 1, hours, groove, corners, extra, objects, rules);
        if (estimate == null) { Block("Check for missing material prices or charges over $999,999.99."); return; }
        static string Price(decimal amount) => amount.ToString("C2", Us);
        UpdateSave(estimate);
        Total.Text = Price(estimate.Total);
        ShowGroups.IsVisible = true;
        OrderSize.Text = $"Opening  {width} × {height} in    /    {Size.Text}";
        OrderLines.Children.Clear();
        var prior = original?.Estimate;
        void Add(string label, string description, decimal price, decimal? savedPrice)
        {
            if (savedPrice is decimal previous && previous != price)
                description += $" · Saved {Price(previous)}";
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10 };
            var text = new StackPanel();
            text.Children.Add(new TextBlock { Text = label, FontWeight = FontWeight.SemiBold });
            text.Children.Add(new TextBlock { Text = description, Foreground = Brush.Parse("#52686B"),
                FontSize = 13, TextWrapping = TextWrapping.Wrap });
            var amount = new TextBlock { Text = Price(price), FontWeight = FontWeight.SemiBold,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            Grid.SetColumn(amount, 1);
            row.Children.Add(text);
            row.Children.Add(amount);
            OrderLines.Children.Add(new Border { Child = row, BorderThickness = new(0, 0, 0, 1),
                BorderBrush = Brush.Parse("#DDE6E3"), Padding = new(0, 0, 0, 5) });
        }
        Add("Frame", $"{Profile.SelectedItem} · Hanging hardware included", estimate.Frame, prior?.Frame);
        Add("Glazing", $"{Glass.SelectedItem} · {materials.Width} × {materials.Height} in", estimate.Glass, prior?.Glass);
        Add("Mats", mats.Names.Length == 0 ? "None" : $"{mats.Border} in border · " +
            string.Join(" / ", mats.Names.Select(n => $"{n} {rates.Boards[n].Code}")), estimate.Mats, prior?.Mats);
        Add("Labor", $"{hours:0.#} hr", estimate.Labor, prior?.Labor);
        Add("Brass corners", corners ? "One set" : "None", estimate.BrassCorners, prior?.BrassCorners);
        Add("Extra openings and cuts", extra == 0 ? (groove ? "V-groove" : "None") :
            $"Extra openings × {extra}" + (groove ? " · V-groove" : ""), estimate.ExtraCuts, prior?.ExtraCuts);
        Add("Mounting", $"{Mount.SelectedItem} and backing" +
            (objects > 0 ? $" · Objects (e.g. coins) × {objects}" : ""), estimate.Mounting, prior?.Mounting);
    }
}
