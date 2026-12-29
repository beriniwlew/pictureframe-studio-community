using Avalonia.Controls;
using Avalonia.Media;
using Microsoft.Data.Sqlite;

namespace PictureFrame;

public partial class CollectorsWindow : Window
{
    private readonly CopyJournal journal;
    private CollectorBook? book;
    private Collector Who => Collector.Samples[Person.SelectedIndex];
    private string Fraction => (string)Mark.SelectedItem!;
    private GalleryPrint? Selected => book?.Stock.Ledger.Prints.SingleOrDefault(p => p.Fraction == Fraction);

    public CollectorsWindow() : this(CopyJournal.Local(), GalleryPrint.Samples[0]) { }

    public CollectorsWindow(CopyJournal journal, GalleryPrint print, Collector? person = null)
    {
        this.journal = journal;
        InitializeComponent();
        Person.ItemsSource = Collector.Samples.Select(c => $"{c.Alias}   ·   {c.Id}").ToArray();
        Person.SelectedIndex = 0;
        Mark.ItemsSource = Collector.Marks;
        Mark.SelectedItem = print.Fraction;
        Done.Click += (_, _) => Close();
        RefreshBook.Click += (_, _) => Load();
        Request.Click += (_, _) => Toggle(Fraction);
        Hold.Click += (_, _) => PlaceHold();
        OpenCopy.Click += (_, _) => Close(Selected?.Key);
        Load();
        if (book != null)
        {
            if (person != null) Mark.SelectedItem = book.PreferredMark(person) ?? print.Fraction;
            var id = book.Stock.Ledger.Read(print.Key).CollectorId;
            var start = person ?? Collector.Find(id) ?? book.Waiting(Fraction).FirstOrDefault();
            if (start != null) Person.SelectedIndex = Collector.Samples.ToList().IndexOf(start);
            Draw();
        }
        Person.SelectionChanged += (_, _) => Draw();
        Mark.SelectionChanged += (_, _) => Draw();
    }

    private void Notice(string text, bool warning = false)
    {
        Message.Text = text;
        Message.Foreground = Brush.Parse(warning ? "#923A24" : "#115748");
    }

    private void Load(Func<string>? operation = null)
    {
        try
        {
            var result = operation?.Invoke();
            book = journal.Collectors();
            Workspace.IsEnabled = true;
            Draw();
            if (result != null) Notice(result);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException
            or SqliteException or System.Text.Json.JsonException)
        {
            Workspace.IsEnabled = false;
            Notice("Saved records unavailable. Refresh and verify before trying again.", true);
        }
    }

    private void Toggle(string item)
    {
        var interest = new Interest(Who.Id, item);
        var add = !book!.Interests.Contains(interest);
        Load(() => !journal.ChangeInterest(interest, add) ? "The record changed. Check the refreshed profile." :
            $"{Who.Alias} · {item} {(add ? "added" : "removed")}. No hold or message was created.");
    }

    private void PlaceHold()
    {
        if (Selected is not GalleryPrint print) return;
        Load(() =>
        {
            var result = journal.Apply(GalleryPrint.Samples.Select(p => p.Key), book!.Stock.Ledger,
                print.Key, CopyAction.PhoneHold, collectorId: Who.Id);
            return result.Result == Outcome.Applied ? $"Phone hold saved for {Who.Alias} on {print.Fraction}. Open the copy to continue."
                : "Hold skipped. Check the updated copy and its commitment.";
        });
    }

    private void Draw()
    {
        if (book == null || Mark.SelectedItem == null || Person.SelectedIndex < 0) return;
        Notice("Practice only. No contact details are collected and no messages are sent.");
        var profile = book.Interests.Where(i => i.CollectorId == Who.Id).Select(i => i.Item).ToHashSet();
        Artists.Children.Clear();
        foreach (var artist in Collector.Artists)
        {
            var check = new CheckBox { Content = artist, IsChecked = profile.Contains(artist) };
            check.Click += (_, _) => Toggle(artist);
            Artists.Children.Add(check);
        }
        Requests.Children.Clear();
        foreach (var mark in Collector.Marks.Where(profile.Contains))
        {
            var button = new Button { Content = $"{mark}    ·    {book.Status(mark)}", Padding = new(8, 5) };
            button.Click += (_, _) => Mark.SelectedItem = mark;
            Requests.Children.Add(button);
        }
        if (Requests.Children.Count == 0) Requests.Children.Add(new TextBlock { Text = "No open requests." });
        var copy = Selected == null ? null : book.Stock.Ledger.Read(Selected.Key);
        Status.Text = book.Status(Fraction);
        var waiting = book.Waiting(Fraction).Select(c => c.Alias).ToArray();
        Waiting.Text = waiting.Length == 0 ? "No requests for this number." : "Requested by " + string.Join(", ", waiting);
        Request.Content = profile.Contains(Fraction) ? "Remove request" : $"Request for {Who.Alias}";
        Request.IsEnabled = copy?.Commitment != Claim.Sold || copy.CollectorId != Who.Id;
        Hold.Content = $"Place phone hold for {Who.Alias}";
        Hold.IsEnabled = copy?.CanOffer == true;
        OpenCopy.IsEnabled = Selected != null;
        OpenCopy.Content = Selected == null ? "No copy received" : $"Open {Selected.Key.Label}";
        ActivityTitle.Text = $"{Who.Alias}   /   Holds, purchases and returns";
        Activity.Children.Clear();
        foreach (var entry in book.Activity(Who.Id))
        {
            var status = entry.ReturnedAt is DateTimeOffset returned
                ? $"Purchased · Returned {returned.LocalDateTime:MMM d, yyyy}" : entry.Purchased ? "Purchased" : "On hold";
            var price = entry.Last.Figures?.Sale is decimal sale ? $" · {MaterialsWindow.Usd(sale)}" : "";
            Activity.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, LineHeight = 21,
                Text = $"{entry.Started.LocalDateTime:MMM d, yyyy}   ·   {status}   ·   {entry.Print.Fraction} / {entry.Print.Key.Label}{price}\n{entry.Finish}" });
        }
        if (Activity.Children.Count == 0) Activity.Children.Add(new TextBlock { Text = "No linked activity yet." });
    }
}
