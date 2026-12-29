using Avalonia;
using Avalonia.Controls;

namespace PictureFrame;

public partial class WorkspaceWindow
{
    private string? profile;

    private void DirectoryRows(string query)
    {
        foreach (var person in CustomerDirectory.Profiles)
        {
            var summary = CustomerDirectory.Read(person.Reference, book, tickets)!;
            var interests = string.Join(", ", summary.Interests);
            if (!$"{person.Caption} {interests}".Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
            var counts = new List<string>();
            if (person.CollectorId != null)
            {
                if (book == null) counts.Add("Gallery unavailable");
                else
                {
                    counts.Add($"Print purchases {summary.Activity.Count(a => a.Purchased && !a.Returned)}");
                    if (interests.Length > 0) counts.Add(interests);
                }
            }
            counts.Add(jobsComplete ? $"Framing jobs {summary.Jobs.Length}" : "Job list incomplete");
            Row(person.Caption, string.Join("   ·   ", counts), () =>
            {
                profile = person.Reference;
                Body.Offset = default;
                return Task.CompletedTask;
            }, "View profile");
        }

        if (query.Length > 0) return;
        var unlinked = tickets.Where(t => t.Job.Request.CustomerReference == null).ToArray();
        if (unlinked.Length == 0) return;
        Section("Alias-only jobs", "These tickets have no directory reference. Matching names stay separate.");
        foreach (var t in unlinked) JobLink(t.Job.Number, t.Job.Ticket, t.Job.Request.Alias, t.Job.Request.Piece, t.Status);
    }

    private void BackToList()
    {
        profile = null;
        Body.Offset = default;
        Reload();
    }

    private void Section(string title, string? hint = null)
    {
        var label = Label(title, 17, Ink, true);
        label.Margin = new Thickness(0, 14, 0, 2);
        Rows.Children.Add(label);
        if (hint != null) Rows.Children.Add(Label(hint, 14, Muted));
    }

    private void JobLink(long number, string ticket, string caption, string piece, string status) =>
        Row($"{ticket}   ·   {piece}", $"{caption}   ·   {status}",
            () => new JobsWindow(drafts, selected: number).ShowDialog(this), "Open job");

    private void ShowProfile(string reference)
    {
        Totals.IsVisible = Spotlight.IsVisible = false;
        Primary.IsVisible = true;
        Primary.Content = Search.Text?.Trim().Length > 0 ? "←  Search results" : "←  All customers";
        primaryAction = () => { profile = null; Body.Offset = default; return Task.CompletedTask; };
        Heading.Text = "Customer unavailable";
        Subheading.Text = "Return to the list and check the reference.";
        ListTitle.Text = "";
        if (CustomerDirectory.Read(reference, book, tickets) is not { } summary) return;
        var person = summary.Person;
        Heading.Text = $"{person.Alias}   ·   {person.Reference}";
        Subheading.Text = $"{person.Role}    /    Check the claim and artwork tag separately at pickup.";
        ListTitle.Text = "Framing jobs";
        Row($"New estimate for {person.Alias}   ·   {person.Reference}", "Check the reference again during job review.",
            () => new CounterWindow(drafts, protectChanges: true, profileForJob: person).ShowDialog(this), "Design a frame");
        if (summary.Jobs.Length == 0)
            Rows.Children.Add(Label(jobsComplete ? "No tickets linked to this reference." : "Job list incomplete.", 14, Muted));
        foreach (var j in summary.Jobs)
            JobLink(j.Number, j.Ticket, $"{(j.Completed ? "Promised" : "Due")} {j.Promised:MMM d, yyyy}", j.Piece, j.Status);

        if (Collector.Find(person.CollectorId) is not Collector c)
        {
            Section("Gallery records", "This profile has no collector reference.");
            return;
        }
        if (book == null)
        {
            Section("Gallery records", "Gallery records are unavailable. Refresh to try again.");
            return;
        }
        Section("Interests & requests");
        Row($"Collector   ·   {c.Id}", summary.Interests.Length == 0 ? "No interests recorded." :
            string.Join("   ·   ", summary.Interests), () => Follow(new CollectorsWindow(journal, GalleryPrint.Samples[0], c)), "Manage");
        Section("Print history", summary.Activity.Length == 0 ? "No holds or purchases recorded." : null);
        foreach (var a in summary.Activity)
        {
            string status = a.Returned ? $"Returned {a.ReturnedAt!.Value.LocalDateTime:MMM d, yyyy}" :
                a.Purchased ? "Purchased" : "On hold";
            string price = a.Purchased && a.Last.Figures?.Sale is decimal sale ? $"   ·   {MaterialsWindow.Usd(sale)}" : "";
            Row($"Invented Sky   ·   {a.Print.Fraction}   ·   {a.Print.Key.Label}",
                $"{status}   ·   {a.Started.LocalDateTime:MMM d, yyyy}{price}   ·   {a.Finish}",
                () => Copy(a.Print.Key), "Current copy");
        }
    }
}
