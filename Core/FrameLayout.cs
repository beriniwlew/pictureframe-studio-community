namespace PictureFrame;

// Total mat width includes the narrow bands exposed by the inner mats.
// Measurements describe a visual mock-up only.
public sealed record FrameLayout
{
    public const decimal Margin = 6m;
    public const decimal Reveal = 0.22m;
    public decimal Rail { get; }
    public decimal Mat { get; }
    public int Layers { get; }
    public decimal Border => Rail + Mat;
    public decimal OutsideWidth { get; }
    public decimal OutsideHeight { get; }
    public decimal Feet(decimal wastePercent) => 2 * (OutsideWidth + OutsideHeight) * (1 + wastePercent / 100) / 12;

    public FrameLayout(decimal width, decimal height, decimal rail, decimal mat, int layers)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (layers is < 0 or > 3) throw new ArgumentOutOfRangeException(nameof(layers));
        if (rail <= 0 || rail >= Margin) throw new ArgumentOutOfRangeException(nameof(rail));
        Rail = rail;
        Layers = layers;
        Mat = layers == 0 ? 0 : mat;
        if (Border >= Margin || (layers > 0 && Mat < .5m + (layers - 1) * Reveal))
            throw new ArgumentOutOfRangeException(nameof(mat));
        OutsideWidth = width + 2 * Border;
        OutsideHeight = height + 2 * Border;
    }
}
