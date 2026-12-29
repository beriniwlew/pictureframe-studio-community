using System.Globalization;
using Avalonia.Platform;
using SkiaSharp;

namespace PictureFrame;

// One Letter page. Customer text is composed independently of product codes,
// hourly quantities, historical estimates and internal material costs.
internal static class CounterPdf
{
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");
    private static string Price(decimal n) => n.ToString("C2", Us);
    internal static string Inches(decimal n)
    {
        var whole = decimal.Truncate(n);
        var fraction = n - whole;
        if (fraction == 0 || fraction * 16 != decimal.Truncate(fraction * 16))
            return n.ToString("0.####", Us);
        int denominator = 16, numerator = (int)(fraction * 16);
        while (numerator % 2 == 0) { numerator /= 2; denominator /= 2; }
        return (whole == 0 ? "" : whole.ToString(Us) + " ") + $"{numerator}/{denominator}";
    }
    private static SKTypeface Font(string weight)
    {
        using var stream = AssetLoader.Open(new Uri($"avares://Avalonia.Fonts.Inter/Assets/Inter-{weight}.ttf"));
        using var data = SKData.Create(stream);
        return SKTypeface.FromData(data) ?? throw new InvalidDataException("Font unavailable.");
    }

    public static byte[] Render(CounterDraft design, byte[] preview, bool workshop) =>
        RenderPage(design, preview, workshop, null);

    public static byte[] Receipt(WorkshopTicket ticket)
    {
        if (!ticket.Completed || ticket.Remaining != 0)
            throw new InvalidOperationException("Complete pickup first.");
        return RenderPage(ticket.Job.Request.Review.Design, [], false, ticket);
    }

    private static byte[] RenderPage(CounterDraft design, byte[] preview, bool workshop, WorkshopTicket? receipt)
    {
        using var output = new MemoryStream();
        using var pdf = SKDocument.CreatePdf(output) ?? throw new InvalidOperationException("PDF unavailable.");
        var canvas = pdf.BeginPage(612, 792);
        using var regular = Font("Regular");
        using var bold = Font("SemiBold");
        using var paint = new SKPaint { IsAntialias = true };
        var ink = SKColor.Parse("14353C");
        var green = SKColor.Parse("17655B");
        var gray = SKColor.Parse("485F61");
        var rule = SKColor.Parse("CDDAD6");
        var paper = SKColor.Parse("F3F2EB");

        void Bar(float x, float y, float w, float h, SKColor color)
        {
            paint.Color = color;
            canvas.DrawRect(x, y, w, h, paint);
        }
        void Text(string value, float x, float y, float size, float max, bool strong = false,
            SKColor? color = null, bool right = false)
        {
            paint.Color = color ?? ink;
            paint.Typeface = strong ? bold : regular;
            paint.TextSize = size;
            if (paint.MeasureText(value) > max) paint.TextSize *= max / paint.MeasureText(value);
            if (paint.TextSize < 8) throw new InvalidDataException("Text too long for print.");
            canvas.DrawText(value, right ? x - paint.MeasureText(value) : x, y, paint);
        }
        void Image(float x, float y, float width, float height)
        {
            Bar(x, y, width, height, paper);
            using var bitmap = SKBitmap.Decode(preview) ?? throw new InvalidDataException("Missing preview.");
            float scale = Math.Min(width / bitmap.Width, height / bitmap.Height);
            float w = bitmap.Width * scale, h = bitmap.Height * scale;
            using var sampling = new SKPaint { FilterQuality = SKFilterQuality.High };
            canvas.DrawBitmap(bitmap, SKRect.Create(x + (width - w) / 2, y + (height - h) / 2, w, h), sampling);
        }

        if (receipt is { Release: { } release })
        {
            var job = receipt.Job;
            Bar(0, 0, 612, 124, ink);
            Text("PictureFrame Studio", 42, 46, 15, 340, true, SKColors.White);
            Text("Practice pickup receipt", 42, 92, 27, 395, true, SKColors.White);
            Text(job.Ticket, 570, 92, 16, 145, true, SKColors.White, true);
            Text("COLLECTED", 42, 169, 11, 140, true, green);
            Text(release.Recorded.LocalDateTime.ToString("MMM d, yyyy  h:mm tt", Us), 570, 169, 13, 300, true, ink, true);
            Text(job.Request.Piece, 42, 212, 20, 528, true);
            Text($"Custom framing   ·   {design.Width} × {design.Height} in opening   ·   {design.Profile}", 42, 240, 13, 528);
            Bar(42, 272, 528, 1, rule);
            void Line(string label, decimal value, float y)
            {
                Text(label, 42, y, 14, 300);
                Text(Price(value), 570, y, 15, 190, true, ink, true);
            }
            Line("Agreed framing price before tax", design.Estimate.Total, 313);
            Line("Simulated deposit", job.Request.Deposit, 356);
            Line("Simulated final payment", receipt.FinalPayment, 399);
            Bar(42, 432, 528, 68, paper);
            Text("Balance due", 58, 474, 18, 280, true);
            Text(Price(receipt.Remaining), 554, 474, 22, 200, true, green, true);
            Text("USD   ·   Framing only   ·   Artwork and tax excluded", 42, 537, 12, 528, color: gray);
            Bar(42, 687, 528, 1, green);
            Text("PRACTICE ONLY", 42, 717, 13, 528, true, green);
            Text("Fictional transaction. No money was collected. This document has no payment value.", 42, 743, 11, 528);
            pdf.EndPage();
            pdf.Close();
            return output.ToArray();
        }

        var d = design;
        var e = d.Estimate;
        var w = CounterEstimate.Inches(d.Width)!.Value;
        var h = CounterEstimate.Inches(d.Height)!.Value;
        var layout = new FrameLayout(w, h, d.Rail, d.Border, d.Mats.Length);
        string opening = $"{Inches(w)} × {Inches(h)} in";
        string outside = $"{Inches(layout.OutsideWidth)} × {Inches(layout.OutsideHeight)} in";
        string blank = $"{Inches(w + 2 * d.Border)} × {Inches(h + 2 * d.Border)} in";
        string glass = d.Glass switch { Glazing.Regular => "Regular glass", Glazing.UV => "UV glass", _ => "Museum-grade acrylic" };
        string mount = d.MuseumMount ? "Museum mounting" : "Standard mounting";
        string objects = d.Objects == 0 ? "" : $"  ·  Object mounts × {d.Objects}";
        var cuts = new List<string>();
        if (d.Groove) cuts.Add("V-groove");
        if (d.Openings > 0) cuts.Add($"Extra openings × {d.Openings}");
        string art = d.Edition == null ? "Sample artwork" : $"{d.Edition.Title}  /  {d.Edition.Artist}";

        Bar(42, 36, 18, 18, green);
        Bar(44, 38, 14, 14, SKColors.White);
        Bar(47, 41, 8, 8, green);
        Text("PictureFrame Studio", 69, 50, 14, 240, true);
        Text(d.Saved.LocalDateTime.ToString("MMMM d, yyyy", Us), 570, 49, 11, 170, color: gray, right: true);
        Bar(42, 68, 528, 1, rule);
        Text(workshop ? "Framing work order" : "Framing estimate", 42, 107, 27, 360, true);
        Text(workshop ? "WORKSHOP  /  PRACTICE" : "SAMPLE PRICING", 570, 104, 10, 157, true, green, true);
        Text(art, 42, 130, 13, 528, color: gray);

        if (workshop)
        {
            Image(42, 150, 212, 135);
            void Measure(string label, string value, float y)
            {
                Text(label, 275, y, 11, 105, true);
                Text(value, 570, y, 12, 182, right: true);
            }
            Measure("Art opening", opening, 170);
            Measure("Glazing size", blank, 202);
            Measure("Outside size", outside, 234);
            Measure("Rail width", Inches(d.Rail) + " in", 266);
            Text("GROUP", 42, 315, 10, 120, true, green);
            Text("SELECTION", 174, 315, 10, 280, true, green);
            Text("RETAIL", 570, 315, 10, 80, true, green, true);
            float y = 325;
            void Row(string title, decimal charge, params string[] lines)
            {
                Bar(42, y, 528, .7f, rule);
                Text(title, 42, y + 19, 11, 116, true);
                Text(Price(charge), 570, y + 19, 11, 91, true, right: true);
                for (int i = 0; i < lines.Length; i++) Text(lines[i], 174, y + 19 + 14 * i, 11, 294);
                y += 36 + (lines.Length - 1) * 14;
            }
            Row("Frame", e.Frame, $"{d.Profile}  ·  {d.ProfileCode}", "Hanging hardware included");
            Row("Glazing", e.Glass, glass);
            var boards = d.Mats.Select((name, i) => $"{i + 1}. {name}  ·  {d.MatCodes[i]}").ToList();
            if (boards.Count > 0) boards.Insert(0, $"{Inches(d.Border)} in total border  ·  Outer to inner");
            else boards.Add("None");
            Row("Mats", e.Mats, boards.ToArray());
            Row("Labor", e.Labor, d.Hours.ToString("0.#", Us) + " hr");
            Row("Brass corners", e.BrassCorners, d.Corners ? "One set" : "None");
            Row("Extra openings and cuts", e.ExtraCuts, cuts.Count == 0 ? "None" : string.Join("  ·  ", cuts));
            Row("Mounting", e.Mounting, mount + " and backing" + objects);
        }
        else
        {
            Image(42, 149, 528, 288);
            Text("Artwork opening  " + opening, 42, 460, 11, 255, true);
            Text("Outside frame  " + outside, 570, 460, 11, 255, true, right: true);
            string mats = d.Mats.Length == 0 ? "No mat" : $"{string.Join(" / ", d.Mats)}  ·  {Inches(d.Border)} in border";
            if (d.Corners) cuts.Insert(0, "Brass corners");
            void Detail(string label, string value, float y)
            {
                Bar(42, y - 20, 528, .6f, rule);
                Text(label, 42, y, 11, 110, true, green);
                Text(value, 164, y, 12, 406);
            }
            Detail("Frame", d.Profile + " with hanging hardware", 502);
            Detail("Matting", mats, 533);
            Detail("Glazing", glass, 564);
            Detail("Mounting", mount + " and backing" + objects, 595);
            Detail("Extras", cuts.Count == 0 ? "None" : string.Join("  ·  ", cuts), 626);
        }
        Bar(42, 650, 528, 1.5f, green);
        Text("Framing before tax", 42, 684, 17, 250, true);
        Text(Price(e.Total), 570, 684, 23, 235, true, green, true);
        Text("USD  ·  Includes labor  ·  Artwork and tax excluded", 42, 705, 10, 528, color: gray);
        Text(workshop ? "Practice only. Verify measurements, hardware fit and special cuts before production."
            : "Practice estimate only. Confirm the design and pricing with the gallery before ordering.",
            42, 737, 10, 528, true);
        Text(d.Openings > 0 || d.Objects > 0
            ? "Illustrative preview. Extra openings and mounted objects are listed separately and are not shown."
            : "Illustrative preview. Colors and proportions may vary. Verify dimensions with the workshop.",
            42, 753, 10, 528, color: gray);
        pdf.EndPage();
        pdf.Close();
        return output.ToArray();
    }
}
