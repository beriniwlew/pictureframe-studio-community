using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Interactivity;

namespace PictureFrame;

public partial class Explorer : Window
{
    private IReadOnlyList<Artwork> inventory = [];
    private Result[] results = [];
    private bool Stale => Offline.IsChecked == true;

    public Explorer() : this(new Demo()) { }

    public Explorer(IInventoryLookup source, DraftFolder? folder = null)
    {
        InitializeComponent();
        drafts = folder ?? DraftFolder.Local();
        SaveDraft.Click += (_, _) => SavePair();
        SetupRates();
        LeftChoice.Edited += MarkEdited;
        RightChoice.Edited += MarkEdited;
        DraftName.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) MarkEdited(); };
        OpenDraft.Click += (_, _) => OpenPair();
        KeepPair.Click += (_, _) => MarkEdited();
        ReplacePair.Click += (_, _) => OpenPair(discard: true);
        Drafts.SelectionChanged += (_, _) => ReplacePrompt.IsVisible = false;
        Catalog.Click += async (_, _) => await new CatalogWindow(Stale).ShowDialog(this);
        Counter.Click += async (_, _) => await new CounterWindow(drafts,
            Works.SelectedIndex >= 0 ? results[Works.SelectedIndex].Art : null).ShowDialog(this);
        Pricing.Click += async (_, _) => await new PricingWindow(drafts).ShowDialog(this);
        Performance.Click += async (_, _) => await new PerformanceWindow(
            Works.SelectedIndex >= 0 ? results[Works.SelectedIndex].Art.Artist : null).ShowDialog(this);
        CheckOrder.Click += async (_, _) => await new OrderWindow().ShowDialog(this);
        Practice.Click += async (_, _) => await new HoldPractice(Stale).ShowDialog(this);
        Compare.IsCheckedChanged += (_, _) =>
        {
            var show = Compare.IsChecked == true;
            Comparison.IsVisible = show;
            Overview.IsVisible = !show;
            Compare.Content = show ? "Close frames   F6" : "Compare frames   F6";
            ShowComparison();
        };
        RecordToggle.IsCheckedChanged += (_, _) =>
        {
            var expanded = RecordToggle.IsChecked == true;
            RecordToggle.Content = expanded ? "Close details   F4" : "Artwork details   F4";
            RunSize.IsVisible = Process.IsVisible = RecordPanel.IsVisible = expanded;
            ShowHistory();
            ShowComparison();
        };
        Opened += async (_, _) =>
        {
            inventory = await source.LoadAsync();
            Refresh();
            Query.Focus();
        };
        Query.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) Refresh(); };
        OnlyAvailable.IsCheckedChanged += (_, _) => Refresh();
        Offline.IsCheckedChanged += (_, _) =>
        {
            OnlyAvailable.IsEnabled = !Stale;
            OnlyAvailable.IsChecked = false;
            Warning.IsVisible = Stale;
            Refresh();
        };
        Works.SelectionChanged += (_, _) => ShowWork();
        Copies.SelectionChanged += (_, _) => ShowHistory();
        // After Enter, the list owns keyboard navigation. Start the next scan
        // before the list can consume its first character as a type-ahead search.
        AddHandler(TextInputEvent, (_, e) =>
        {
            if (!Copies.IsKeyboardFocusWithin && !RecordToggle.IsKeyboardFocusWithin && !Compare.IsKeyboardFocusWithin) return;
            if (string.IsNullOrWhiteSpace(e.Text)) return;
            Query.Focus();
            Query.Text = e.Text;
            Query.CaretIndex = e.Text.Length;
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        Query.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            if (results.Length == 0)
                Query.SelectAll();
            else
            {
                Copies.UpdateLayout();
                Copies.ContainerFromIndex(Copies.SelectedIndex)?.Focus();
            }
            e.Handled = true;
        };
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.F6 && e.KeyModifiers == KeyModifiers.None && Details.IsVisible)
        {
            Compare.IsChecked = Compare.IsChecked != true;
            e.Handled = true;
        }
        else if (e.Key == Key.F4 && e.KeyModifiers == KeyModifiers.None && Details.IsVisible)
        {
            RecordToggle.IsChecked = RecordToggle.IsChecked != true;
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            Query.Clear();
            OnlyAvailable.IsChecked = false;
            Query.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.F && (e.KeyModifiers.HasFlag(KeyModifiers.Control)
                                 || e.KeyModifiers.HasFlag(KeyModifiers.Meta)))
        {
            Query.Focus();
            Query.SelectAll();
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    private static TextBlock Text(string value, double size = 14, bool bold = false, string color = "#18343C") =>
        new() { Text = value, FontSize = size, Foreground = Brush.Parse(color),
                FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal };

    private static Control Card(Result result)
    {
        var art = result.Art;
        var labels = new StackPanel { Spacing = 4 };
        labels.Children.Add(Text(art.Title, 15, true));
        labels.Children.Add(Text(art.Artist, 13, false, "#52686B"));
        var row = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 12 };
        row.Children.Add(new Landscape(art.Palette) { Width = 68, Height = 44 });
        row.Children.Add(labels);
        AutomationProperties.SetName(row, $"{art.Title}, {art.Artist}");
        return row;
    }

    private void Refresh()
    {
        var previous = Works.SelectedIndex >= 0 ? results[Works.SelectedIndex] : null;
        var selected = previous?.Matches.ElementAtOrDefault(Copies.SelectedIndex)?.Id;
        var next = Inventory.Search(inventory, Query.Text ?? "", OnlyAvailable.IsChecked == true, Stale).ToArray();
        Works.SelectedIndex = -1;
        results = next;
        Count.Text = $"WORKS   {results.Length} / {inventory.Count}";
        Details.IsVisible = results.Length > 0;
        Empty.IsVisible = !Details.IsVisible;
        Empty.Text = "No matches. Press Esc to reset the search.";
        Works.ItemsSource = results.Select(Card).ToArray();
        if (results.Length == 0) return;
        Works.SelectedIndex = Math.Max(0, Array.FindIndex(results, r => r.Art == previous?.Art));
        var matches = results[Works.SelectedIndex].Matches;
        for (int i = 0; i < matches.Count; i++)
        {
            if (matches[i].Id != selected) continue;
            Copies.SelectedIndex = i;
            break;
        }
    }

    private void ShowComparison()
    {
        ComparisonSummary.Text = "";
        if (Works.SelectedIndex < 0) return;
        var work = results[Works.SelectedIndex].Art;
        Process.Text = $"{work.Year}   /   {work.Process}";
        if (!Comparison.IsVisible) return;
        Process.Text += $"   ·   Full edition {EditionText.Text}";
        LeftChoice.Display(work, false);
        RightChoice.Display(work, true);
        if (draftEdition != EditionKey.From(work))
        {
            draftEdition = EditionKey.From(work);
            LoadRates(false);
            DraftName.Clear();
            dirty = false;
            ReloadPairs("Local practice drafts. Save before changing artwork.");
        }
        ComparisonSummary.Text = $"{SummaryLabel.Text}   {Totals.Text}";
    }

    private void ShowWork()
    {
        if (Works.SelectedIndex < 0) return;
        var result = results[Works.SelectedIndex];
        var art = result.Art;
        var ed = art.Edition;
        TitleText.Text = art.Title;
        Artist.Text = $"{art.Artist}    /    {art.Medium}  ·  {art.Width} × {art.Height} in";
        Frame.Text = art.Frame;
        EditionText.Text = $"{ed.Size} numbered  ·  {ed.Proofs} AP";
        var single = result.Matches.Count == 1;
        SummaryLabel.Text = single ? "COPY STATUS" : "AVAILABLE IN RESULTS";
        Totals.Text = Stale ? "Needs confirmation" :
            single ? result.Matches[0].Status.ToString() :
            $"{result.Available(Kind.Numbered)} numbered  ·  {result.Available(Kind.Proof)} AP";
        ShowComparison();
        Preview.Child = new Landscape(art.Palette);
        Copies.ItemsSource = result.Matches.Select(copy => Row(ed, copy)).ToArray();
        Copies.SelectedIndex = 0;
        ShowHistory();
    }

    private Control Row(Edition edition, Impression copy)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,1.5*,1.3*") };
        var status = Stale ? "Unverified" : copy.Status.ToString();
        var color = Stale || copy.Status == Condition.Reserved ? "#87450B" :
            copy.Status == Condition.Available ? "#106250" : "#536171";
        string[] fields = [edition.Label(copy), copy.Id, status, copy.Location];
        for (int i = 0; i < fields.Length; i++)
        {
            var cell = Text(fields[i], 14, i is 0 or 2, i == 2 ? color : "#18343C");
            Grid.SetColumn(cell, i);
            row.Children.Add(cell);
        }
        AutomationProperties.SetName(row, string.Join(", ", fields));
        return row;
    }

    private void ShowHistory()
    {
        if (Works.SelectedIndex < 0 || Copies.SelectedIndex < 0) return;
        var matches = results[Works.SelectedIndex].Matches;
        if (Copies.SelectedIndex >= matches.Count) return;
        var copy = matches[Copies.SelectedIndex];
        var edition = results[Works.SelectedIndex].Art.Edition;
        HistoryLabel.Text = RecordPanel.IsVisible
            ? $"COPY HISTORY   /   {copy.Id}   /   {edition.Label(copy)}"
            : $"LAST ACTIVITY   /   {copy.Id}";
        Earlier.Text = copy.EarlierEvent;
        SourceRecord.Text = copy.SourceRecord is null
            ? "Source record missing · Check with the inventory lead."
            : $"Source record   ·   {copy.SourceRecord}";
        History.Text = copy.History;
    }
}
