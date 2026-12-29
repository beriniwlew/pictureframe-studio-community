namespace PictureFrame;

// The only values exchanged with the optional companion.
public enum GuideStep
{
    Offline, Begin, Saved, Accepted, Received, CheckMaterials, Hold, Prepared, Working,
    Inspect, Rework, Transfer, Counter, Paid, Completed, Ask
}

public static class GuideCheckpoint
{
    public static string Describe(GuideStep step) => step switch
    {
        GuideStep.Begin => "Round 1 | Trial open. Ask which screen is visible.",
        GuideStep.Saved => "Round 1 | Design saved. Offer to stop here.",
        GuideStep.Accepted => "Round 2 | Job accepted. Check the label before intake.",
        GuideStep.Received => "Round 2 | Received outside the workshop. Confirm location.",
        GuideStep.CheckMaterials => "Round 2 | Intake clear. Check design and materials.",
        GuideStep.Hold => "Hold | Stop and ask what the warning says.",
        GuideStep.Prepared => "Round 2 | Prepared. Offer to stop here.",
        GuideStep.Working => "Round 3 | Work in progress. Ask what comes next.",
        GuideStep.Inspect => "Round 3 | Awaiting inspection. Ask for the inspection result.",
        GuideStep.Rework => "Round 3 | Rework required. Check the issue before finishing again.",
        GuideStep.Transfer => "Round 3 | Inspection passed. Offer a break before the counter move.",
        GuideStep.Counter => "Round 4 | Moved to counter. Check whether Jobs says Ready for pickup.",
        GuideStep.Paid => "Round 4 | Payment simulated. Pickup remains pending.",
        GuideStep.Completed => "Round 4 | Picked up. Offer the receipt and wrap up.",
        GuideStep.Ask => "Uncertain | Confirm the screen with the operator before proceeding.",
        _ => "Offline | No current checkpoint. Ask the operator."
    };

    // Never return arbitrary file contents, even if another program replaced the file.
    public static string Read(string path)
    {
        try
        {
            var file = new FileInfo(path);
            if (file.Exists && file.LinkTarget == null && file.Length is > 0 and <= 240)
            {
                var line = File.ReadAllText(path).Trim();
                foreach (var step in Enum.GetValues<GuideStep>())
                    if (line == Describe(step)) return Describe(step);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return Describe(GuideStep.Offline);
    }
}
