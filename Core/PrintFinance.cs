namespace PictureFrame;

public enum SaleFormat { Unknown, Framed, Unframed }

// Each revision is a complete cumulative snapshot. Never sum revisions together.
public sealed record PrintFinance(decimal Acquisition, decimal Materials, decimal Hours,
    decimal HourlyCost, decimal Other, decimal? Sale)
{
    public SaleFormat Format { get; init; }
    public DateOnly? Acquired { get; init; }

    public bool Valid => Enum.IsDefined(Format) && (Sale != null || Format == SaleFormat.Unknown)
        && OrderCheck.ValidMoney(Acquisition) && OrderCheck.ValidMoney(Materials)
        && OrderCheck.ValidMoney(Other) && OrderCheck.ValidMoney(HourlyCost)
        && Hours is >= 0 and <= 999 && decimal.Round(Hours, 2) == Hours
        && (Hours == 0 || HourlyCost > 0) && (Sale == null || OrderCheck.ValidMoney(Sale.Value));

    public decimal Labor => OrderCheck.Line(Hours, HourlyCost)!.Value;
    public decimal Cost => Acquisition + Materials + Labor + Other;
    public decimal? Profit => Sale - Cost;
    public decimal? Margin => Sale > 0 ? decimal.Round(Profit!.Value * 100 / Sale.Value, 1,
        MidpointRounding.AwayFromZero) : null;
}
