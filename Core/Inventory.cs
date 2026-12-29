namespace PictureFrame;

public enum Condition { Available, Reserved, Sold }
public enum Kind { Numbered, Proof }

public record Impression(string Id, Kind Kind, int Number, Condition Status, string Location,
    string History, string EarlierEvent, string? SourceRecord);
public record Edition(int Size, int Proofs, IReadOnlyList<Impression> Copies)
{
    public string Fraction(Impression copy) =>
        $"{copy.Number}/{(copy.Kind == Kind.Proof ? Proofs : Size)}";

    public string Label(Impression copy) =>
        copy.Kind == Kind.Proof ? $"AP {Fraction(copy)}" : Fraction(copy);
}

public record Artwork(string Title, string Artist, int Width, int Height, string Medium, string Frame, int Palette, int Year, string Process, Edition Edition);
public interface IInventoryLookup
{
    Task<IReadOnlyList<Artwork>> LoadAsync();
}

public record Result(Artwork Art, IReadOnlyList<Impression> Matches)
{
    public int Available(Kind kind) => Matches.Count(c => c.Kind == kind && c.Status == Condition.Available);
}

public static class Inventory
{
    public static IEnumerable<Result> Search(IEnumerable<Artwork> works, string query, bool available, bool stale)
    {
        var terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var art in works)
        {
            var matches = art.Edition.Copies.Where(copy =>
            {
                if (available && (stale || copy.Status != Condition.Available)) return false;
                var text = $"{art.Title} {art.Artist} {copy.Id} {art.Edition.Label(copy)} {copy.Location}";
                return terms.All(term =>
                {
                    if (term.Equals("AP", StringComparison.OrdinalIgnoreCase)) return copy.Kind == Kind.Proof;
                    if (char.IsAsciiDigit(term[0]) && term.Contains('/'))
                    {
                        var fraction = art.Edition.Fraction(copy);
                        return term.EndsWith('/') ? fraction.StartsWith(term, StringComparison.Ordinal) : fraction == term;
                    }
                    return text.Contains(term, StringComparison.OrdinalIgnoreCase);
                });
            }).ToArray();
            if (matches.Length > 0) yield return new(art, matches);
        }
    }
}
