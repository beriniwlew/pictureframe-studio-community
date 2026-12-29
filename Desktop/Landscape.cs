using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace PictureFrame;

// Original miniature landscapes. Work in one coordinate system for thumbnails and detail.
public sealed class Landscape(int palette, int? colorOverride = null) : Control
{
    private static readonly string[][] Colors = [
        ["#E99470","#FFE0A8","#BA7776","#725872","#383E56","#182E39"],
        ["#87B5CD","#F8EFDA","#91A9BC","#577E98","#30506B","#152F46"],
        ["#F0B44A","#FBE3AA","#D9974F","#B45837","#733B36","#3F2E33"],
        ["#7CB9B0","#FFE4B7","#8FB8AD","#508988","#225B63","#123C48"]
    ];

    public override void Render(DrawingContext dc)
    {
        var c = Colors[colorOverride ?? palette];
        IBrush Ink(int index) => Brush.Parse(c[index]);
        using var clip = dc.PushClip(new Rect(Bounds.Size));
        using var scale = dc.PushTransform(Matrix.CreateScale(Bounds.Width / 480, Bounds.Height / 240));
        var random = new Random(743 + palette);
        dc.FillRectangle(Ink(0), new Rect(0, 0, 480, 240));
        double sun = palette % 2 == 0 ? 310 : 162;
        dc.DrawEllipse(Ink(1), null, new Point(sun, 75), 35, 35);
        for (int i = 0; i < 22; i++)
            dc.FillRectangle(Ink(1), new Rect(random.Next(460), random.Next(26, 97), random.Next(7, 58), 1));

        void Fill(int color, IEnumerable<Point> points)
        {
            var shape = new StreamGeometry();
            using (var g = shape.Open())
            {
                g.BeginFigure(points.First(), true);
                foreach (var p in points.Skip(1)) g.LineTo(p);
                g.EndFigure(true);
            }
            dc.DrawGeometry(Ink(color), null, shape);
        }

        for (int layer = 0; layer < 3; layer++)
        {
            var ridge = new List<Point> { new(0, 164) };
            for (int x = 0; x <= 480; x += 4)
            {
                var y = 80 + layer * 23 + 18 * Math.Sin(x / 46.0 + palette + layer * 2)
                    + 8 * Math.Cos(x / 15.0 + palette) + random.Next(6);
                ridge.Add(new Point(x, y));
            }
            ridge.Add(new Point(480, 164));
            Fill(layer + 2, ridge);
        }
        dc.FillRectangle(Ink(3), new Rect(0, 164, 480, 76));
        for (int i = 0; i < 180; i++)
        {
            var y = random.Next(164, 240);
            var x = random.Next(480);
            dc.FillRectangle(Ink(Math.Abs(x - sun) < 28 ? 1 : random.Next(2, 5)),
                new Rect(x, y, random.Next(4, 44), 1.5));
        }
        Fill(5, [new(0,155), new(206,215), new(360,239), new(480,201), new(480,240), new(0,240)]);
        for (int i = 0; i < 46; i++)
        {
            double x = random.Next(160), y = 163 + x * .29, h = random.Next(25, 129) * (1 - x / 190);
            for (int j = 0; j < 4; j++)
            {
                double top = y - h + j * .19 * h, w = h * (.08 + j * .03);
                Fill(5, [new(x, top), new(x-w, top+h*.44), new(x+w, top+h*.44)]);
            }
        }
    }
}
