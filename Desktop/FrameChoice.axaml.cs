using Avalonia;
using Avalonia.Automation;
using Avalonia.Media;
using Avalonia.Controls.Templates;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using System.Text.Json;

namespace PictureFrame;

public partial class FrameChoice : UserControl
{
    // Rendered offline. Every sample has six inches of space around the art,
    // irrespective of the rail and mat, so both viewboxes share a scale.
    internal record Sample(string Name, string Mat, int Width, int Height,
        decimal Rail, decimal Border, string File, string Outer, string Inner, string Trim)
    {
        public override string ToString() => $"{Name}  ·  {Mat}";

        public Bitmap Load()
        {
            using var stream = AssetLoader.Open(Asset(File));
            return new Bitmap(stream);
        }
    }

    private static Uri Asset(string file) => new($"avares://PictureFrame.Studio/Frames/{file}");
    internal static readonly Sample[] Samples = LoadSamples();

    private static Sample[] LoadSamples()
    {
        using var stream = AssetLoader.Open(Asset("index.json"));
        return JsonSerializer.Deserialize<Sample[]>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }

    private record Finish(string Name, string Hex);
    private record Inches(decimal Value)
    {
        public override string ToString() => $"{Value:0.##} in";
    }

    private readonly ComboBox[] mats = new ComboBox[3];
    private Artwork? current;
    private Sample? loaded;
    private bool updating;

    public FrameChoice()
    {
        InitializeComponent();
        SetupEstimate();
        var finishes = Samples.DistinctBy(s => s.Name).ToArray();
        var palette = finishes.Select(s => new Finish(s.Mat.Replace(" mat", ""), s.Outer))
            .Concat(finishes.Select(s => new Finish(s.Trim, s.Inner))).ToArray();
        Moulding.ItemsSource = finishes.Select(s => s.Name).ToArray();
        Layers.ItemsSource = new[] { "No mat", "Single", "Double", "Triple" };
        Rail.ItemsSource = Enumerable.Range(3, 6).Select(i => new Inches(i / 4m)).ToArray();
        MatWidth.ItemsSource = Enumerable.Range(4, 11).Select(i => new Inches(i / 4m)).ToArray();
        string[] names = ["Top", "Second", "Third"];
        for (var i = 0; i < mats.Length; i++)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("76,*") };
            row.Children.Add(new TextBlock { Text = names[i], Classes = { "label" } });
            var picker = mats[i] = new ComboBox
            {
                ItemsSource = palette,
                ItemTemplate = new FuncDataTemplate<Finish>((f, _) =>
                {
                    var line = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 8 };
                    line.Children.Add(new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(3),
                        BorderBrush = Brush.Parse("#999999"), BorderThickness = new Thickness(1),
                        Background = Brush.Parse(f.Hex) });
                    line.Children.Add(new TextBlock { Text = f.Name });
                    return line;
                })
            };
            AutomationProperties.SetName(picker, names[i] + " mat color");
            Grid.SetColumn(picker, 1);
            row.Children.Add(picker);
            Colors.Children.Add(row);
        }

        foreach (var field in mats.Append(Moulding).Append(Rail).Append(Layers).Append(MatWidth))
            field.SelectionChanged += (_, _) => { if (!updating) Draw(); };
        StylesList.SelectionChanged += (_, _) => ApplyPreset();
        Reset.Click += (_, _) => ApplyPreset();
        Design.IsCheckedChanged += (_, _) =>
        {
            Editor.IsVisible = Design.IsChecked == true;
            Design.Content = Editor.IsVisible ? "Done" : "Customize";
        };
    }

    public void Display(Artwork work, bool alternative)
    {
        if (current == work) return;
        current = work;
        SetAmounts(new(null, null, null, null, null));
        Side.Text = alternative ? "DESIGN B" : "DESIGN A";
        AutomationProperties.SetName(StylesList, alternative ? "Frame B preset" : "Frame A preset");
        var options = Samples.Where(s => s.Width == work.Width && s.Height == work.Height).ToArray();
        Stage.Width = (work.Width + 12) * 10;
        Stage.Height = (work.Height + 12) * 10;
        Art.Child = new Landscape(work.Palette);
        StylesList.ItemsSource = options;
        StylesList.SelectedItem = alternative
            ? options.FirstOrDefault(s => s.Name != work.Frame)
            : options.FirstOrDefault(s => s.Name == work.Frame);
        if (StylesList.SelectedItem == null) ApplyPreset();
    }

    private void ApplyPreset()
    {
        Stage.IsVisible = Design.IsEnabled = StylesList.SelectedItem is Sample;
        if (StylesList.SelectedItem is not Sample sample)
        {
            Measurements.Text = "No sample for this size";
            Design.IsChecked = Reset.IsVisible = false;
            return;
        }
        updating = true;
        Moulding.SelectedItem = sample.Name;
        Rail.SelectedItem = new Inches(sample.Rail);
        MatWidth.SelectedItem = new Inches(sample.Border - sample.Rail);
        Layers.SelectedIndex = 2;
        mats[0].SelectedItem = mats[0].Items.Cast<Finish>().Single(f => f.Hex == sample.Outer);
        mats[1].SelectedItem = mats[1].Items.Cast<Finish>().Single(f => f.Hex == sample.Inner);
        mats[2].SelectedIndex = 1;
        updating = false;
        Draw();
    }

    private void Draw()
    {
        if (StylesList.SelectedItem is not Sample preset || Rail.SelectedItem is not Inches rail ||
            MatWidth.SelectedItem is not Inches mat || Layers.SelectedIndex < 0) return;
        var sample = StylesList.Items.Cast<Sample>().Single(s => s.Name == (string?)Moulding.SelectedItem);
        if (loaded != sample)
        {
            var previous = Surround.Source as Bitmap;
            Surround.Source = sample.Load();
            previous?.Dispose();
            loaded = sample;
        }
        var design = new FrameLayout(sample.Width, sample.Height, rail.Value, mat.Value, Layers.SelectedIndex);
        MatWidth.IsEnabled = design.Layers > 0;
        for (int i = 0; i < mats.Length; i++) Colors.Children[i].IsVisible = i < design.Layers;
        var colors = mats.Take(design.Layers).Select(m => ((Finish)m.SelectedItem!).Hex).ToArray();
        var original = new FrameLayout(sample.Width, sample.Height, sample.Rail, sample.Border - sample.Rail, 2);
        var modified = sample != preset || design != original || !colors.SequenceEqual([preset.Outer, preset.Inner]);
        var description = design.Layers == 0 ? "No mat" : ((Finish)mats[0].SelectedItem!).Name;
        StylesList.SelectionBoxItemTemplate = modified
            ? new FuncDataTemplate<Sample>((_, _) => new TextBlock
                { Text = $"Custom · {sample.Name} · {description}", TextTrimming = TextTrimming.CharacterEllipsis })
            : null;
        Custom.IsVisible = Reset.IsVisible = modified;
        Surround.IsVisible = !modified;
        if (modified)
            Custom.Set((Bitmap)Surround.Source!, original, design, colors.Select(c => Brush.Parse(c)).ToArray());
        RefreshMaterials(true);
        Measurements.Text = $"≈ {design.OutsideWidth:0.##} × {design.OutsideHeight:0.##} in outside  ·  {rail} rail";
    }
}
