using Avalonia.Input;

namespace PictureFrame;

public partial class HoldPractice
{
    private record Stop(Place Place)
    {
        public override string ToString() => NameOf(Place);
    }

    private static string NameOf(Place place) => place switch
    {
        Place.CabinetA2 => "Cabinet A2",
        Place.CabinetB4 => "Cabinet B4",
        Place.TravelingShow => "Traveling show",
        Place.WithBuyer => "With buyer",
        _ => place.ToString()
    };

    private static string EventText(CopyEvent entry) => entry.Action switch
    {
        CopyAction.Dispatch => $"Sent  ·  {NameOf(entry.After.Location)} → {NameOf(entry.After.Destination!.Value)}",
        CopyAction.Arrive => $"Label matched  ·  Received at {NameOf(entry.After.Location)}",
        _ => $"{Describe(entry.Action)}  ·  {entry.After.Availability}"
    };

    private void SetupTransfers()
    {
        Destination.SelectionChanged += (_, _) =>
            Move.IsEnabled = !Stale && Destination.SelectedItem is Stop;
        Move.Click += (_, _) =>
        {
            if (Destination.SelectedItem is Stop stop)
                Try(CopyAction.Dispatch, stop.Place);
        };
        Receive.Click += (_, _) => ConfirmArrival();
        Scan.PropertyChanged += (_, e) =>
        {
            if (e.Property == Avalonia.Controls.TextBox.TextProperty)
                Receive.IsEnabled = !Stale && Scan.IsVisible && !string.IsNullOrWhiteSpace(Scan.Text);
        };
        Scan.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            if (!string.IsNullOrWhiteSpace(Scan.Text)) ConfirmArrival();
        };
        Transfers.Click += (_, _) =>
        {
            for (int i = 1; i < Prints.Length; i++)
            {
                int index = (Labels.SelectedIndex + i) % Prints.Length;
                if (!ledger.Read(Prints[index].Key).InTransit) continue;
                Labels.SelectedIndex = index;
                break;
            }
        };
    }

    private void ConfirmArrival()
    {
        var target = ledger.Read(Selected).Destination;
        Try(CopyAction.Arrive, target, Scan.Text);
        if (Scan.IsVisible) Scan.Focus();
    }

    private void ShowTransfer(CopyState copy)
    {
        // A label or destination selected for a different copy must never carry over.
        Scan.Clear();
        Destination.SelectedIndex = -1;
        var stops = Enum.GetValues<Place>().Where(copy.CanSendTo).Select(p => new Stop(p)).ToArray();
        Destination.ItemsSource = stops;
        Destination.IsVisible = Move.IsVisible = !copy.InTransit && copy.Location != Place.WithBuyer;
        Scan.IsVisible = Receive.IsVisible = copy.InTransit;
        Scan.IsEnabled = !Stale;
        Destination.IsEnabled = !Stale && stops.Length > 0;
        Move.IsEnabled = Receive.IsEnabled = false;
        if (!Stale && stops.Length == 1) Destination.SelectedIndex = 0;

        int pending = Prints.Count(p => ledger.Read(p.Key).InTransit);
        Transfers.IsVisible = pending > (copy.InTransit ? 1 : 0);
        Transfers.Content = $"{pending} in transit →";
        RouteLabel.Text = copy.InTransit ? "AWAITING RECEIPT" : "LOCATION";
        Route.Text = copy.Destination is Place target
            ? $"{NameOf(copy.Location)}  →  {NameOf(target)}"
            : copy.Location == Place.WithBuyer ? "Handed to buyer"
            : copy.Frame is { Stage: not WorkAction.Pass } ? "Workshop · Awaiting frame approval"
            : stops.Length > 0 ? $"Send from {NameOf(copy.Location)}"
            : "Physical check required before moving";
    }
}
