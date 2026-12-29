using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace PictureFrame;

// Reuse the rendered profile. Scale corners uniformly and stretch only
// the straight runs. The art stays centered on the original six-inch inset.
public sealed class FrameSurface : Control
{
    private Bitmap? source;
    private FrameLayout? original;
    private FrameLayout? layout;
    private IBrush[] colors = [];

    private bool showGroove, showCorners;

    public void Set(Bitmap bitmap, FrameLayout preset, FrameLayout design, IBrush[] mats, bool groove = false, bool corners = false)
    {
        source = bitmap;
        original = preset;
        layout = design;
        colors = mats;
        showGroove = groove;
        showCorners = corners;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (layout == null || original == null || source == null) return;
        var units = Bounds.Width / (double)(layout.OutsideWidth + 2 * (FrameLayout.Margin - layout.Border));
        var pixels = source.Size.Width / (double)(original.OutsideWidth + 2 * (FrameLayout.Margin - original.Border));
        var width = Bounds.Width;
        var height = Bounds.Height;
        var edge = units * (double)(FrameLayout.Margin - layout.Border);
        var opening = units * (double)(FrameLayout.Margin - layout.Mat);
        var outer = new Rect(0, 0, width, height).Deflate(edge);
        var shadow = new BoxShadows(new BoxShadow { OffsetY = 2, Blur = 6, Color = Color.Parse("#55000000") });
        context.DrawRectangle(Brushes.White, null, new RoundedRect(outer), shadow);

        static double[] Cuts(double length, double outside, double inside) =>
            [outside, inside, length - inside, length - outside];

        var start = pixels * (double)(FrameLayout.Margin - original.Border);
        var end = pixels * (double)(FrameLayout.Margin - original.Mat);
        var sx = Cuts(source.Size.Width, start, end);
        var sy = Cuts(source.Size.Height, start, end);
        var dx = Cuts(width, edge, opening);
        var dy = Cuts(height, edge, opening);
        for (int y = 0; y < 3; y++)
        for (int x = 0; x < 3; x++)
        {
            if (x == 1 && y == 1) continue;
            // A slight overlap along each straight run prevents hairlines at fractional scales.
            var bleedX = x == 1 ? .6 : 0;
            var bleedY = y == 1 ? .6 : 0;
            context.DrawImage(source,
                new Rect(sx[x], sy[y], sx[x+1] - sx[x], sy[y+1] - sy[y]),
                new Rect(dx[x] - bleedX, dy[y] - bleedY, dx[x+1] - dx[x] + 2 * bleedX, dy[y+1] - dy[y] + 2 * bleedY));
        }

        var bevel = Brush.Parse("#FAF8EF");
        for (int i = 0; i < layout.Layers; i++)
        {
            double inset = i == 0 ? opening :
                units * (double)(FrameLayout.Margin - (layout.Layers - i) * FrameLayout.Reveal);
            var band = new Rect(0, 0, width, height).Deflate(inset);
            context.FillRectangle(colors[i], band);
            var lip = units * (double)(FrameLayout.Margin - (layout.Layers - i - 1) * FrameLayout.Reveal);
            context.FillRectangle(bevel, new Rect(0, 0, width, height).Deflate(lip - .55));
        }

        if (showGroove && layout.Mat > 1.5m)
        {
            var cut = new Rect(Bounds.Size).Deflate(units * (double)(FrameLayout.Margin - 1.5m));
            context.DrawRectangle(null, new Pen(Brush.Parse("#755D41"), 1.1), cut);
            context.DrawRectangle(null, new Pen(bevel, .8), cut.Deflate(1));
        }
        if (showCorners) DrawSleeves(context, outer, opening - edge);
    }

    // Each quadrant contains one naturally lit corner with one rail of outer
    // padding. Keep the original orientations so all shadows fall the same way.
    private static readonly Lazy<Bitmap> Sleeves = new(() =>
    {
        using var stream = AssetLoader.Open(new Uri("avares://PictureFrame.Studio/Frames/corner-sleeves.png"));
        return new Bitmap(stream);
    });

    private static void DrawSleeves(DrawingContext context, Rect outer, double rail)
    {
        var image = Sleeves.Value;
        double quadrant = image.Size.Width / 2;
        double size = 5 * rail;
        for (int y = 0; y < 2; y++)
        for (int x = 0; x < 2; x++)
        {
            var src = new Rect(x * quadrant, y * quadrant, quadrant, quadrant);
            var dest = new Rect(x == 0 ? outer.Left - rail : outer.Right + rail - size,
                y == 0 ? outer.Top - rail : outer.Bottom + rail - size, size, size);
            // Very short rails can bring opposing sleeves together.
            using var clip = context.PushClip(new Rect(
                x == 0 ? outer.Left - rail : outer.Center.X,
                y == 0 ? outer.Top - rail : outer.Center.Y,
                outer.Width / 2 + rail, outer.Height / 2 + rail));
            context.DrawImage(image, src, dest);
        }
    }
}
