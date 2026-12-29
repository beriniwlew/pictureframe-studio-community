using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace PictureFrame;

public partial class GlossaryWindow : Window
{
    private record Entry(string Topic, string Term, string Definition);
    private static readonly Entry[] Terms = ReadTerms().ToArray();

    private static IEnumerable<Entry> ReadTerms()
    {
        using var reader = new StreamReader(typeof(GlossaryWindow).Assembly.GetManifestResourceStream("glossary.txt")!);
        string topic = "";
        while (reader.ReadLine() is string line)
        {
            if (line.StartsWith("# ")) topic = line[2..];
            else if (topic.Length > 0 && line.Length > 0)
            {
                var parts = line.Split(" — ", 2);
                yield return new(topic, parts[0], parts[1]);
            }
        }
    }

    public GlossaryWindow()
    {
        InitializeComponent();
        Opened += (_, _) => Query.Focus();
        Done.Click += (_, _) => Close();
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        Query.TextChanged += (_, _) => ShowTerms();
        ShowTerms();
    }

    private void ShowTerms()
    {
        string search = Query.Text?.Trim() ?? "";
        bool Match(string value) => value.Contains(search, StringComparison.OrdinalIgnoreCase);
        var results = Terms.Where(t => Match(t.Term) || Match(t.Definition) || Match(t.Topic))
            .OrderByDescending(t => t.Term.StartsWith(search, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(t => Match(t.Term)).ToArray();
        Count.Text = results.Length == 0 ? "No matching terms. Try a shorter phrase." :
            $"{results.Length} of {Terms.Length} entries   ·   Practice workflows";
        Results.Offset = default;
        Definitions.Children.Clear();
        foreach (var entry in results)
        {
            var panel = new StackPanel { Spacing = 5 };
            panel.Children.Add(new TextBlock { Text = entry.Topic, Foreground = Brush.Parse("#17695F"), FontSize = 12 });
            panel.Children.Add(new TextBlock { Text = entry.Term, FontSize = 16, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
            panel.Children.Add(new TextBlock { Text = entry.Definition, LineHeight = 21, TextWrapping = TextWrapping.Wrap });
            Definitions.Children.Add(new Border { Child = panel, Padding = new Thickness(15), Background = Brushes.White, CornerRadius = new(8) });
        }
    }
}
