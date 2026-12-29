using System.Globalization;
using Microsoft.Data.Sqlite;
using Avalonia.Controls;

namespace PictureFrame;

public partial class PickupWindow : Window
{
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");
    private WorkshopTicket ticket = null!;
    private Guid operation;
    private readonly JobStore store = null!;

    public PickupWindow() { InitializeComponent(); Submit.IsEnabled = false; }

    internal PickupWindow(JobStore store, WorkshopTicket ticket) : this()
    {
        this.store = store;
        this.ticket = ticket;
        CloseForm.Click += (_, _) => Close();
        Submit.Click += async (_, _) =>
        {
            if (this.ticket.Completed) await Export();
            else Save();
        };
        foreach (var field in new[] { Claim, TagEntry, Staff })
            field.TextChanging += (_, _) =>
            {
                if (this.ticket.Remaining == 0 && !this.ticket.Completed) ResetVerification();
            };
        Render();
    }

    public byte[] CreateReceipt() => CounterPdf.Receipt(ticket);

    private void ResetVerification()
    {
        Handoff.IsChecked = false;
        Handoff.IsVisible = false;
        Submit.Content = "Verify claim and tag";
        Directions.Text = "Paid in full. The artwork is still at the counter. Verify the claim and tag before recording pickup.";
    }

    private void Render()
    {
        operation = Guid.NewGuid();
        var r = ticket.Job.Request;
        Subject.Text = $"{ticket.Job.Ticket}   ·   {r.CustomerLabel}   ·   {r.Piece}";
        Price.Text = r.Review.Design.Estimate.Total.ToString("C2", Us);
        Deposit.Text = r.Deposit.ToString("C2", Us);
        Final.Text = ticket.FinalPayment.ToString("C2", Us);
        Balance.Text = ticket.Remaining.ToString("C2", Us);
        bool pay = ticket.Remaining > 0;
        Fields.IsVisible = !ticket.Completed;
        AmountPanel.IsVisible = pay;
        Handoff.IsVisible = false;
        Handoff.IsChecked = false;
        Claim.Text = TagEntry.Text = Amount.Text = "";
        Submit.IsEnabled = ticket.Completed || ticket.PickupReady;
        Phase.Text = ticket.Completed ? "PICKED UP   /   PRACTICE RECEIPT" :
            pay ? "1   /   VERIFY AND SETTLE" : "2   /   CONFIRM RELEASE";
        Directions.Text = ticket.Completed ?
            $"Collected {ticket.Release!.Recorded.LocalDateTime:MMM d, yyyy  h:mm tt}. The practice receipt can be saved again from Jobs." :
            pay ? "Enter the claim and tag from the two items. Record the exact remaining balance. Use fictional details only." :
            "Paid in full. The artwork is still at the counter. Verify the claim and tag before recording pickup.";
        Submit.Content = ticket.Completed ? "Save receipt PDF" : pay ? "Record simulated payment" : "Verify claim and tag";
        Message.Text = "No real payment, email or customer notification.";
    }

    private void Save()
    {
        if (!Submit.IsEnabled) return;
        var pay = ticket.Remaining > 0;
        decimal amount = 0;
        if (pay && (!decimal.TryParse(Amount.Text?.Trim(), NumberStyles.AllowDecimalPoint, Us, out amount)
            || amount != ticket.Remaining))
        {
            Message.Text = "Enter the exact remaining balance in dollars and cents.";
            return;
        }
        if (!pay && Handoff.IsVisible && Handoff.IsChecked != true)
        {
            Message.Text = "Confirm the simulated handoff before recording pickup.";
            return;
        }
        var input = new PickupRequest(operation, ticket.Job.Number, ticket.Intake.State.Version,
            ticket.Checks.Count, ticket.Work.Count, pay ? PickupAction.Settle : PickupAction.Release,
            TagEntry.Text?.Trim() ?? "", Staff.Text?.Trim() ?? "", amount, !pay);
        try
        {
            var claim = Claim.Text?.Trim() ?? "";
            if (!pay && !Handoff.IsVisible)
            {
                store.VerifyRelease(input, claim);
                Handoff.IsVisible = true;
                Directions.Text = "Claim and artwork tag match. Confirm the fictional handoff separately.";
                Message.Text = "Verified. The piece is still recorded at the counter.";
                Submit.Content = "Record pickup";
                return;
            }
            ticket = store.Pickup(input, claim);
            Render();
            Message.Text = pay ? "Payment recorded. Pickup is still pending." : "Pickup recorded. No real payment was taken.";
        }
        catch (InvalidDataException e) { Message.Text = e.Message; }
        catch (Exception e) when (e is IOException or SqliteException or UnauthorizedAccessException or
            System.Text.Json.JsonException or FormatException or OverflowException)
        {
            Submit.IsEnabled = false;
            Message.Text = "Save unconfirmed. Return to Jobs and check history before retrying.";
        }
    }

    private async Task Export()
    {
        try
        {
            var bytes = CreateReceipt();
            Message.Text = await CounterWindow.SaveLocalPdf(StorageProvider, bytes, "Save practice receipt",
                $"practice-receipt-{ticket.Job.Ticket}.pdf") ?? "Receipt export canceled.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or
            NotSupportedException or InvalidOperationException or ArgumentException)
        {
            Message.Text = "Could not save the receipt. Check the folder and try a new filename.";
        }
    }
}
