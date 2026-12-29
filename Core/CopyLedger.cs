namespace PictureFrame;

// One in-memory exercise. Keys are scoped to a gallery, never to a fraction.
public readonly record struct CopyKey(string Gallery, string Label);
public enum Place { Gallery, CabinetA2, CabinetB4, Workshop, TravelingShow, WithBuyer }
public enum Claim { None, Phone, Counter, Sold }
public enum Inspection { Pending, Passed, Missing, WrongLabel, Damaged, Recheck }
public enum CopyAction
{
    Verify, PhoneHold, CounterHold, Dispatch, Arrive, Cancel, BuyerReturn, Sell,
    ReportMissing, ReportWrongLabel, ReportDamage, Resolve, StartFrame, FinishFrame, RejectFrame, PassFrame,
    RecordFigures
}
public enum Outcome { Applied, Offline, WrongCopy, LabelMismatch, AlreadyClaimed, CheckFirst, InvalidStep, Changed }

public record CopyState(Place Location, Claim Commitment, Inspection Check, Place? Destination = null)
{
    public string? CollectorId { get; init; }
    public bool FrameCostsConfirmed { get; init; }
    public bool NeedsFrameCosts => Frame != null && !FrameCostsConfirmed;
    public PrintFinance? Figures { get; init; }
    public GalleryFrame? Frame { get; init; }
    public bool Checked => Check == Inspection.Passed;
    public bool HasProblem => Check is Inspection.Missing or Inspection.WrongLabel or Inspection.Damaged;
    public bool NeedsReview => HasProblem || Check == Inspection.Recheck;
    public bool InTransit => Destination.HasValue;
    public bool OnSite => !InTransit && Location is Place.Gallery or Place.CabinetA2 or Place.CabinetB4;
    public bool CanOffer => OnSite && Checked && Commitment == Claim.None;

    public bool CanSendTo(Place destination)
    {
        if (InTransit || Location == destination || NeedsReview || Frame is { Stage: not WorkAction.Pass }) return false;
        // Away locations can only send the copy back to the gallery for inspection.
        if (Location is Place.Workshop or Place.TravelingShow) return destination == Place.Gallery;
        if (!OnSite || !Checked) return false;
        return destination switch
        {
            Place.Gallery or Place.CabinetA2 or Place.CabinetB4 => true,
            Place.Workshop => Commitment is Claim.Phone or Claim.Counter,
            Place.TravelingShow => Commitment == Claim.None,
            _ => false
        };
    }

    public string Availability => Commitment switch
    {
        _ when InTransit => "In transit",
        _ when HasProblem => "Blocked",
        _ when Check == Inspection.Recheck => "Recheck needed",
        Claim.Sold => "Sold",
        Claim.Phone or Claim.Counter => "Reserved",
        _ when Location == Place.TravelingShow => "At show",
        _ when Location == Place.Workshop => "In workshop",
        _ => CanOffer ? "Available" : "Needs confirmation"
    };

    public bool Allows(CopyAction action, Place? destination = null) => action switch
    {
        CopyAction.RecordFigures => true,
        CopyAction.StartFrame => Location == Place.Workshop && !InTransit && Frame == null &&
            Commitment is Claim.Phone or Claim.Counter,
        CopyAction.FinishFrame => Frame?.Stage is WorkAction.Start or WorkAction.Fail,
        CopyAction.RejectFrame or CopyAction.PassFrame => Frame?.Stage == WorkAction.Finish,
        CopyAction.Verify => OnSite && Check is Inspection.Pending or Inspection.Recheck,
        CopyAction.ReportMissing or CopyAction.ReportWrongLabel or CopyAction.ReportDamage =>
            OnSite && !HasProblem,
        CopyAction.Resolve => HasProblem,
        CopyAction.PhoneHold or CopyAction.CounterHold => CanOffer,
        CopyAction.Dispatch => destination is Place target && CanSendTo(target),
        CopyAction.Arrive => InTransit && Destination == destination,
        CopyAction.Sell =>
            OnSite && Checked && Commitment is Claim.Phone or Claim.Counter,
        CopyAction.Cancel => Commitment is Claim.Phone or Claim.Counter,
        CopyAction.BuyerReturn => Location == Place.WithBuyer,
        _ => false
    };

    internal CopyState Apply(CopyAction action, Place? destination, GalleryFrame? frame, PrintFinance? figures) => action switch
    {
        CopyAction.RecordFigures => this with { Figures = figures, FrameCostsConfirmed = Frame != null },
        CopyAction.StartFrame => this with { Frame = frame },
        CopyAction.FinishFrame => this with { Frame = Frame! with { Stage = WorkAction.Finish } },
        CopyAction.RejectFrame => this with { Frame = Frame! with { Stage = WorkAction.Fail } },
        CopyAction.PassFrame => this with { Frame = Frame! with { Stage = WorkAction.Pass } },
        CopyAction.Verify => this with { Check = Inspection.Passed },
        CopyAction.ReportMissing => this with { Check = Inspection.Missing },
        CopyAction.ReportWrongLabel => this with { Check = Inspection.WrongLabel },
        CopyAction.ReportDamage => this with { Check = Inspection.Damaged },
        CopyAction.Resolve => this with { Check = Inspection.Recheck },
        CopyAction.PhoneHold => this with { Commitment = Claim.Phone },
        CopyAction.CounterHold => this with { Commitment = Claim.Counter },
        CopyAction.Dispatch => this with { Destination = destination, Check = Inspection.Pending },
        CopyAction.Arrive => this with { Location = Destination!.Value, Destination = null },
        CopyAction.Cancel => this with { CollectorId = null, Commitment = Claim.None, Check = NeedsReview ? Check : Inspection.Pending },
        CopyAction.BuyerReturn => this with { CollectorId = null, Figures = Figures is null ? null : Figures with { Sale = null, Format = SaleFormat.Unknown },
            Location = Place.Gallery, Commitment = Claim.None, Check = Inspection.Pending },
        CopyAction.Sell => this with { Figures = figures, FrameCostsConfirmed = Frame != null && figures != null, Location = Place.WithBuyer, Commitment = Claim.Sold, Check = Inspection.Pending },
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };
}

public sealed record CopyEvent(CopyKey Key, CopyAction Action, CopyState After, DateTimeOffset RecordedAt);

public sealed class CopyLedger
{
    private readonly Dictionary<CopyKey, CopyState> copies;
    private readonly List<CopyEvent> events = [];
    private readonly object gate = new();

    public IReadOnlyList<GalleryPrint> Prints { get; }

    public CopyLedger(IEnumerable<CopyKey> keys, IEnumerable<GalleryPrint>? received = null)
    {
        var extra = received?.ToArray() ?? [];
        copies = keys.Concat(extra.Select(p => p.Key)).Distinct()
            .ToDictionary(k => k, _ => new CopyState(Place.Gallery, Claim.None, Inspection.Pending));
        Prints = GalleryPrint.Samples.Where(p => copies.ContainsKey(p.Key)).Concat(extra).ToArray();
    }

    // Replay only legal transitions. Keep the original time and reject a mismatched result.
    public static CopyLedger Restore(IEnumerable<CopyKey> keys, IEnumerable<CopyEvent> records, IEnumerable<GalleryPrint>? received = null)
    {
        var ledger = new CopyLedger(keys, received);
        foreach (var entry in records)
        {
            if (entry.After is null || entry.RecordedAt == default ||
                !Enum.IsDefined(entry.Action) || !Enum.IsDefined(entry.After.Location) ||
                (entry.After.Destination is Place place && !Enum.IsDefined(place)))
                throw new InvalidDataException("Invalid practice event.");
            var target = entry.Action == CopyAction.Arrive ? entry.After.Location : entry.After.Destination;
            if (ledger.TryApply(entry.Key, entry.Action, false, target, entry.Key.Label,
                    entry.Action == CopyAction.StartFrame ? entry.After.Frame : null,
                    entry.Action is CopyAction.RecordFigures or CopyAction.Sell ? entry.After.Figures : null,
                    entry.Action is CopyAction.PhoneHold or CopyAction.CounterHold ? entry.After.CollectorId : null) != Outcome.Applied ||
                ledger.Read(entry.Key) != entry.After)
                throw new InvalidDataException("Inconsistent practice history.");
            ledger.events[^1] = entry;
        }
        return ledger;
    }

    public CopyState Read(CopyKey key)
    {
        lock (gate) return copies[key];
    }

    public CopyEvent[] History(CopyKey key)
    {
        lock (gate) return events.Where(entry => entry.Key == key).Reverse().ToArray();
    }

    // Serialize competing requests inside this exercise only. No cross-device protection.
    public Outcome TryApply(CopyKey key, CopyAction action, bool offline,
        Place? destination = null, string? scannedLabel = null, GalleryFrame? frame = null, PrintFinance? figures = null,
        string? collectorId = null)
    {
        lock (gate)
        {
            if (offline) return Outcome.Offline;
            if (!copies.TryGetValue(key, out var state)) return Outcome.WrongCopy;
            if (!state.Allows(action, destination))
            {
                if (action is CopyAction.PhoneHold or CopyAction.CounterHold)
                    return state.Commitment == Claim.None ? Outcome.CheckFirst : Outcome.AlreadyClaimed;
                return Outcome.InvalidStep;
            }
            if (action == CopyAction.Arrive &&
                !string.Equals(scannedLabel?.Trim(), key.Label, StringComparison.OrdinalIgnoreCase))
                return Outcome.LabelMismatch;

            if (action == CopyAction.StartFrame && (frame?.CanStart(key) != true || !Prints.Contains(frame.Print)))
                return Outcome.InvalidStep;
            if (action == CopyAction.RecordFigures && (figures == null || (figures == state.Figures && !state.NeedsFrameCosts)))
                return Outcome.InvalidStep;
            // Legacy and temporary exercises can replay a handoff with no known selling price.
            if (action == CopyAction.Sell && figures == null && state.Figures != null)
                return Outcome.InvalidStep;
            if (figures != null && (!figures.Valid ||
                (state.Frame != null && figures.Format == SaleFormat.Unframed) || action is not (CopyAction.RecordFigures or CopyAction.Sell) ||
                figures.Sale.HasValue != (action == CopyAction.Sell || state.Commitment == Claim.Sold)))
                return Outcome.InvalidStep;
            if (collectorId != null && (Collector.Find(collectorId) == null ||
                action is not (CopyAction.PhoneHold or CopyAction.CounterHold))) return Outcome.InvalidStep;
            var next = state.Apply(action, destination, frame, figures);
            if (collectorId != null) next = next with { CollectorId = collectorId };
            copies[key] = next;
            events.Add(new CopyEvent(key, action, next, DateTimeOffset.UtcNow));
            return Outcome.Applied;
        }
    }
}
