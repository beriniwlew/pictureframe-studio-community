using System.Text.Json;

namespace PictureFrame;

public sealed record PriceSheet(int Revision, PricingRules Rules);

public sealed class DraftFolder(string directory)
{
    public Action<GuideStep>? OnPracticeStep { get; init; }
    public JobStore Jobs => new(this, Path.Combine(directory, "Jobs"));

    public static DraftFolder Local() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PictureFrameStudio", "PracticeDrafts"));

    private static readonly JsonSerializerOptions Options = new()
    {
        IgnoreReadOnlyProperties = true,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public void Save(FramingDraft draft) => Append(directory, draft);

    public void SaveRates(MaterialRates rates) => Append(Path.Combine(directory, "Rates"), rates);

    public MaterialRates LatestRates()
    {
        var path = Path.Combine(directory, "Rates");
        if (!Directory.Exists(path)) return PracticeRates.Sample();
        var latest = Directory.EnumerateFiles(path, "*.json").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
        if (latest == null) return PracticeRates.Sample();
        using var file = File.OpenRead(latest);
        if (file.Length <= 65536 && JsonSerializer.Deserialize<MaterialRates>(file, Options) is { } rates &&
            PracticeRates.Supports(rates)) return rates;
        throw new InvalidDataException("Unknown material rate sheet.");
    }

    private string PricingPath => Path.Combine(directory, "Pricing");

    public PriceSheet LatestPricing()
    {
        if (!Directory.Exists(PricingPath)) return new(0, PricingRules.Sample);
        var latest = Directory.EnumerateFiles(PricingPath, "*.json").OrderDescending(StringComparer.Ordinal).FirstOrDefault();
        if (latest == null) return new(0, PricingRules.Sample);
        return ReadPricingFile(latest);
    }

    public PriceSheet PricingRevision(int revision) => revision == 0
        ? new(0, PricingRules.Sample)
        : ReadPricingFile(Path.Combine(PricingPath, $"{revision:D8}.json"));

    private static PriceSheet ReadPricingFile(string latest)
    {
        using var file = File.OpenRead(latest);
        if (file.Length <= 65536 && JsonSerializer.Deserialize<PriceSheet>(file, Options) is { Revision: > 0 } sheet &&
            sheet.Rules.Valid && Path.GetFileName(latest) == $"{sheet.Revision:D8}.json") return sheet;
        throw new InvalidDataException("Check the latest pricing file.");
    }

    public PriceSheet SavePricing(int revision, PricingRules rules)
    {
        if (!rules.Valid || revision is < 0 or >= 99999999) throw new InvalidDataException("Invalid rules.");
        if (LatestPricing().Revision != revision) throw new IOException("Pricing changed.");
        var sheet = new PriceSheet(revision + 1, rules);
        Append(PricingPath, sheet, $"{sheet.Revision:D8}");
        return sheet;
    }

    private static void Append<T>(string directory, T draft, string? key = null)
    {
        Directory.CreateDirectory(directory);
        var file = Path.Combine(directory, (key ?? Guid.NewGuid().ToString("N")) + ".json");
        var temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, draft, Options);
                stream.Flush(true);
            }
            File.Move(temp, file);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    private string CounterPath => Path.Combine(directory, "Counter");

    public void SaveCounter(CounterDraft draft)
    {
        if (!draft.Valid) throw new InvalidDataException("Invalid counter design.");
        Append(CounterPath, draft);
        OnPracticeStep?.Invoke(GuideStep.Saved);
    }

    public CounterDraft[] ReadCounter(EditionKey? edition, out int skipped) =>
        ReadFiles<CounterDraft>(CounterPath, d => d.Valid, d => d.Edition == edition, out skipped)
            .OrderByDescending(d => d.Saved).ToArray();

    public FramingDraft[] Read(EditionKey edition, out int skipped) =>
        ReadFiles<FramingDraft>(directory, draft =>
            draft is { Version: 1 or 2, Name.Length: > 0 and <= 60 } &&
            !string.IsNullOrWhiteSpace(draft.Name) &&
            (draft.Version == 1 ? draft.Rates == null :
                draft.Rates != null && PracticeRates.Supports(draft.Rates)),
            d => d.Edition == edition, out skipped).OrderByDescending(d => d.Saved).ToArray();

    private static List<T> ReadFiles<T>(string directory, Func<T, bool> valid, Func<T, bool> include,
        out int skipped) where T : class
    {
        skipped = 0;
        var result = new List<T>();
        if (!Directory.Exists(directory)) return [];
        foreach (var path in Directory.EnumerateFiles(directory, "*.json"))
        {
            try
            {
                using var file = File.OpenRead(path);
                if (file.Length > 65536) { skipped++; continue; }
                var draft = JsonSerializer.Deserialize<T>(file, Options);
                if (draft == null || !valid(draft)) { skipped++; continue; }
                if (include(draft)) result.Add(draft);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                skipped++;
            }
        }
        return result;
    }
}
