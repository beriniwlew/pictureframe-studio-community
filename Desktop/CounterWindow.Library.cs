using Avalonia.Controls;
using Avalonia.Media;
using System.Text.Json;

namespace PictureFrame;

public partial class CounterWindow
{
    private readonly DraftFolder folder;
    private CounterDraft? original;
    private CounterEstimate? current;
    private CounterDraft[] saved = [];
    private bool dirty, confirmOpen;
    private EditionKey? Edition => art == null ? null : EditionKey.From(art);

    private static bool FileError(Exception e) =>
        e is IOException or InvalidDataException or JsonException or UnauthorizedAccessException;

    private PricingRules? rules;

    private PricingRules? ReadPricing()
    {
        try { return folder.LatestPricing().Rules; }
        catch (Exception e) when (FileError(e)) { return null; }
    }

    private MaterialRates? ReadRates()
    {
        try { return folder.LatestRates(); }
        catch (Exception e) when (FileError(e)) { return null; }
    }

    private void SetRates(MaterialRates? value)
    {
        rates = value;
        Profile.ItemsSource = profiles.Select(p => rates == null ? p.Name :
            $"{p.Name}   ·   {rates.Mouldings[p.Name].Code}").ToArray();
    }

    private void SetupLibrary()
    {
        Jobs.Click += async (_, _) => await new JobsWindow(folder).ShowDialog(this);
        ReviewJob.Click += async (_, _) =>
        {
            if (original != null && !dirty && current != null && art == null)
                await new JobsWindow(folder, original, profileForJob: customer).ShowDialog(this);
        };
        SaveDesign.Click += (_, _) => SaveCurrent();
        Browse.Click += (_, _) => ShowLibrary(!Library.IsVisible);
        CancelOpen.Click += (_, _) => ShowLibrary(false);
        SavedList.SelectionChanged += (_, _) => ResetPrompt();
        OpenDesign.Click += (_, _) => OpenCurrent();
    }

    private void Note(string message)
    {
        SaveNote.Text = message;
        SaveNote.IsVisible = message.Length > 0;
    }

    private void UpdateSave(CounterEstimate? estimate)
    {
        current = estimate;
        ReviewJob.IsVisible = false;
        PdfStatus.IsVisible = false;
        ExportPdf.IsEnabled = SaveDesign.IsEnabled = current != null;
        SaveDesign.Content = original == null ? "Save design" : "Save a copy";
        if (original == null) { Note(""); return; }
        string text = "Saved estimate " + original.Estimate.Total.ToString("C2", Us);
        if (estimate != null)
        {
            var delta = estimate.Total - original.Estimate.Total;
            text += delta == 0 ? (estimate == original.Estimate ? " · Same amounts" : " · Charges changed")
                : $" · {Math.Abs(delta).ToString("C2", Us)} {(delta > 0 ? "higher" : "lower")} now";
        }
        Note(text);
    }

    private CounterDraft? Snapshot()
    {
        if (current == null || rates == null || Package.SelectedItem is not MatSet mats) return null;
        var profile = profiles[Profile.SelectedIndex];
        return new CounterDraft(1, DateTimeOffset.UtcNow, Edition,
            OpeningWidth.Text!, OpeningHeight.Text!, profile.Name, rates.Mouldings[profile.Name].Code,
            profile.Rail, mats.Border, mats.Names, mats.Names.Select(n => rates.Boards[n].Code).ToArray(),
            (Glazing)Glass.SelectedIndex, Mount.SelectedIndex == 1, (decimal)Hours.SelectedItem!,
            Groove.IsChecked == true, Corners.IsChecked == true, Openings.SelectedIndex, Objects.SelectedIndex, current);
    }

    private void SaveCurrent()
    {
        var draft = Snapshot();
        if (draft == null) return;
        try { folder.SaveCounter(draft); }
        catch (Exception e) when (FileError(e))
        {
            Note("Could not save. Check the local practice folder and disk space.");
            return;
        }
        original = draft;
        dirty = false;
        ReviewJob.IsVisible = art == null && current != null;
        SaveDesign.Content = "Save a copy";
        Note($"Saved on this computer · {draft.Saved.LocalDateTime:T}");
    }

    private void ResetPrompt()
    {
        confirmOpen = false;
        OpenDesign.IsEnabled = SavedList.SelectedIndex >= 0;
        OpenDesign.Content = "Open design";
        OpenNote.Text = "Opening uses current practice rates. Your saved copy stays intact.";
    }

    private void ShowLibrary(bool visible)
    {
        Library.IsVisible = visible;
        Editor.IsVisible = !visible;
        Browse.IsVisible = !visible;
        if (!visible) return;
        SavedList.Items.Clear();
        saved = [];
        try
        {
            saved = folder.ReadCounter(Edition, out var skipped);
            LibraryNote.Text = $"{art?.Title ?? "Sample artwork"} · This computer · " +
                (saved.Length == 0 ? "No designs saved here yet." : "Newest first") +
                (skipped > 0 ? $" · Skipped {skipped} unreadable or unsupported files." : "");
        }
        catch (Exception e) when (FileError(e))
        {
            LibraryNote.Text = "Could not read the local practice folder.";
        }
        foreach (var draft in saved)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
            var description = new StackPanel { Spacing = 4 };
            description.Children.Add(new TextBlock { FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap,
                Text = $"{draft.Width} × {draft.Height} in   ·   {draft.Profile} {draft.ProfileCode}   ·   {Glass.Items[(int)draft.Glass]}" });
            description.Children.Add(new TextBlock { FontSize = 13, TextWrapping = TextWrapping.Wrap,
                Text = $"{draft.Saved.LocalDateTime:MMM d, yyyy  h:mm:ss tt}   ·   " +
                    (draft.Mats.Length == 0 ? "No mat" : string.Join(" / ", draft.Mats)) +
                    (draft.Corners ? "   ·   Brass corners" : "") + (draft.Groove ? "   ·   V-groove" : "") });
            var price = new TextBlock { Text = draft.Estimate.Total.ToString("C2", Us), FontSize = 18,
                FontWeight = FontWeight.SemiBold, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            Grid.SetColumn(price, 1);
            row.Children.Add(description);
            row.Children.Add(price);
            SavedList.Items.Add(row);
        }
        SavedList.SelectedIndex = saved.Length > 0 ? 0 : -1;
        ResetPrompt();
    }

    private void OpenCurrent()
    {
        if (SavedList.SelectedIndex < 0) return;
        var draft = saved[SavedList.SelectedIndex];
        var latest = ReadRates();
        var latestRules = ReadPricing();
        if (latestRules == null)
        {
            OpenNote.Text = "Pricing rules unavailable. The current design has not changed.";
            return;
        }
        int profile = Array.FindIndex(profiles, p => p.Name == draft.Profile && p.Rail == draft.Rail);
        var mats = Package.Items.Cast<MatSet>().FirstOrDefault(m =>
            m.Border == draft.Border && m.Names.SequenceEqual(draft.Mats));
        if (latest == null || profile < 0 || mats == null ||
            latest.Mouldings[draft.Profile].Code != draft.ProfileCode ||
            !draft.MatCodes.SequenceEqual(draft.Mats.Select(n => latest.Boards[n].Code)))
        {
            OpenNote.Text = "Check the material list and product codes. The current design has not changed.";
            return;
        }
        if (dirty && !confirmOpen)
        {
            confirmOpen = true;
            OpenDesign.Content = "Discard edits and open";
            OpenNote.Text = "This replaces unsaved edits. Go back to save them first.";
            return;
        }

        ForCustomer(null);
        resetting = true;
        rules = latestRules;
        SetRates(latest);
        original = draft;
        OpeningWidth.Text = draft.Width;
        OpeningHeight.Text = draft.Height;
        Profile.SelectedIndex = profile;
        Package.SelectedItem = mats;
        Glass.SelectedIndex = (int)draft.Glass;
        Mount.SelectedIndex = draft.MuseumMount ? 1 : 0;
        Hours.SelectedItem = draft.Hours;
        Groove.IsChecked = draft.Groove;
        Corners.IsChecked = draft.Corners;
        Openings.SelectedIndex = draft.Openings;
        Objects.SelectedIndex = draft.Objects;
        Extras.IsExpanded = false;
        ToggleGroups(false);
        resetting = false;
        Draw();
        dirty = false;
        ReviewJob.IsVisible = art == null && current != null;
        ShowLibrary(false);
    }
}
