namespace PictureFrame;

public partial class Explorer
{
    private readonly DraftFolder drafts;
    private EditionKey? draftEdition;
    private bool dirty;

    private void MarkEdited()
    {
        dirty = true;
        ReplacePrompt.IsVisible = false;
        DraftMessage.Text = "Unsaved changes. Save both before switching artwork or closing.";
    }

    private void ReloadPairs(string message)
    {
        try
        {
            var entries = drafts.Read(draftEdition!, out int skipped);
            Drafts.ItemsSource = entries;
            Drafts.SelectedIndex = entries.Length == 0 ? -1 : 0;
            OpenDraft.IsEnabled = entries.Length > 0;
            DraftMessage.Text = message + (skipped > 0 ? $" Skipped {skipped} unreadable or unsupported files." : "");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Drafts.ItemsSource = null;
            OpenDraft.IsEnabled = false;
            DraftMessage.Text = message + " Cannot read the local drafts folder.";
        }
    }

    private void SavePair()
    {
        if (draftEdition == null) return;
        if (DraftName.Text?.Trim() is not { Length: > 0 } name)
        {
            DraftMessage.Text = "Name this pair before saving.";
            DraftName.Focus();
            return;
        }
        if (LeftChoice.CapturePlan() is not FramePlan left || RightChoice.CapturePlan() is not FramePlan right)
        {
            DraftMessage.Text = "Check both designs and enter valid USD amounts or leave them blank.";
            return;
        }
        try
        {
            drafts.Save(new(currentRates == null ? 1 : 2, name, DateTimeOffset.UtcNow, draftEdition, left, right, currentRates));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            DraftMessage.Text = "Could not save on this computer. Check disk space and folder access.";
            return;
        }
        dirty = ReplacePrompt.IsVisible = false;
        ReloadPairs($"Saved a new copy of {name} on this computer.");
    }

    private void OpenPair(bool discard = false)
    {
        if (Drafts.SelectedItem is not FramingDraft draft || draft.Edition != draftEdition ||
            !LeftChoice.Supports(draft.Left) || !RightChoice.Supports(draft.Right))
        {
            DraftMessage.Text = "Cannot reopen both designs with the current samples. Neither design changed.";
            return;
        }
        if (dirty && !discard)
        {
            DraftMessage.Text = "Opening this pair replaces your unsaved edits.";
            ReplacePrompt.IsVisible = true;
            KeepPair.Focus();
            return;
        }
        UseRates(draft.Rates, false);
        LeftChoice.RestorePlan(draft.Left);
        RightChoice.RestorePlan(draft.Right);
        DraftName.Text = draft.Name;
        dirty = ReplacePrompt.IsVisible = false;
        DraftMessage.Text = $"Opened {draft.Name}. Save both creates a new copy.";
    }
}
