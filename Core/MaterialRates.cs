namespace PictureFrame;

public sealed record MaterialRate(string Code, decimal? Cost, int Width = 0, int Height = 0)
{
    public bool Valid => Code is { Length: > 0 and <= 32 } && !string.IsNullOrWhiteSpace(Code) &&
        (Cost == null || Cost is >= 0 and <= 9999.99m && decimal.Round(Cost.Value, 2) == Cost) &&
        (Width == 0 && Height == 0 || Width is >= 1 and <= 200 && Height is >= 1 and <= 200);
}

public sealed record MatCost(MaterialRate Board, decimal Share, bool Fits, decimal? Amount);
public sealed record MaterialCost(MaterialRate Rail, decimal Feet, decimal? RailCost,
    decimal Width, decimal Height, MatCost[] Mats)
{
    public decimal? Total => Mats.Aggregate(RailCost, (amount, mat) => amount + mat.Amount);
}

// Each confirmed rate sheet is a snapshot. Dimensional estimates exclude tax, setup and salvage.
public sealed record MaterialRates(DateTimeOffset Saved, decimal WastePercent, bool WholeSheets,
    Dictionary<string, MaterialRate> Mouldings, Dictionary<string, MaterialRate> Boards)
{
    public bool Valid => WastePercent is >= 0 and <= 100 &&
        Mouldings.Values.All(r => r is { Valid: true, Width: 0 }) &&
        Boards.Values.All(r => r is { Valid: true, Width: > 0 });

    public MaterialCost Calculate(FrameLayout layout, string finish, IReadOnlyList<string> mats)
    {
        if (!Valid || mats.Count != layout.Layers)
            throw new ArgumentException("Check material rates and mat count.");
        static decimal? Money(decimal? value) => value.HasValue
            ? decimal.Round(value.Value, 2, MidpointRounding.AwayFromZero) : null;

        var rail = Mouldings[finish];
        var feet = layout.Feet(WastePercent);
        var width = layout.OutsideWidth - 2 * layout.Rail;
        var height = layout.OutsideHeight - 2 * layout.Rail;
        MatCost Layer(string key)
        {
            var board = Boards[key];
            bool fits = (width <= board.Width && height <= board.Height) ||
                        (height <= board.Width && width <= board.Height);
            var share = WholeSheets ? 1m : width * height / (board.Width * board.Height);
            return new(board, share, fits, fits ? Money(board.Cost * share) : null);
        }

        return new(rail, feet, Money(rail.Cost * feet), width, height, mats.Select(Layer).ToArray());
    }
}
