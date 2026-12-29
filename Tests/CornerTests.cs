using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using PictureFrame;
using Xunit;

public class CornerTests
{
    [AvaloniaFact]
    public void SleevesFollowTheProfileAtAllFourCorners()
    {
        var dir = Directory.CreateTempSubdirectory();
        var w = new CounterWindow(new DraftFolder(dir.FullName));
        w.Show();
        try
        {
            var surface = w.FindControl<FrameSurface>("Surface")!;
            var toggle = w.FindControl<CheckBox>("Corners")!;
            foreach (var (width, height, profile, rail) in new[] {
                (20, 14, 0, 15), (11, 19, 1, 10), (15, 15, 3, 12.5), (26, 12, 2, 15) })
            {
                w.FindControl<TextBox>("OpeningWidth")!.Text = width.ToString();
                w.FindControl<TextBox>("OpeningHeight")!.Text = height.ToString();
                w.FindControl<ComboBox>("Profile")!.SelectedIndex = profile;
                w.UpdateLayout();
                var size = new PixelSize((width + 12) * 10, (height + 12) * 10);
                byte[] Draw(bool enabled)
                {
                    toggle.IsChecked = enabled;
                    using var target = new RenderTargetBitmap(size);
                    target.Render(surface);
                    if (enabled && Environment.GetEnvironmentVariable("PFS_COUNTER") is string folder)
                        target.Save(Path.Combine(folder, $"hardware-{profile}.png"));
                    var bytes = new byte[size.Width * size.Height * 4];
                    var handle = System.Runtime.InteropServices.GCHandle.Alloc(bytes, System.Runtime.InteropServices.GCHandleType.Pinned);
                    try { target.CopyPixels(new PixelRect(size), handle.AddrOfPinnedObject(), bytes.Length, size.Width * 4); }
                    finally { handle.Free(); }
                    return bytes;
                }
                var bare = Draw(false);
                var fitted = Draw(true);
                bool Different(int x, int y)
                {
                    int offset = (y * size.Width + x) * 4;
                    return !bare.AsSpan(offset, 4).SequenceEqual(fitted.AsSpan(offset, 4));
                }
                // Double mat has a 25-unit border. Check both arms including the
                // collar region, beyond the short strokes of the earlier mockup.
                int mid = (int)(35 - rail / 2);
                int collar = (int)(35 + rail * 1.8);
                foreach (int x in new[] { 0, 1 })
                foreach (int y in new[] { 0, 1 })
                {
                    int X(int d) => x == 0 ? d : size.Width - d - 1;
                    int Y(int d) => y == 0 ? d : size.Height - d - 1;
                    Assert.True(Different(X(mid), Y(collar)));
                    Assert.True(Different(X(collar), Y(mid)));
                    Assert.False(Different(X(62), Y(62)));
                    Assert.False(Different(size.Width / 2, Y(mid)));
                }
                Assert.True(bare.AsSpan().SequenceEqual(Draw(false)));
            }
        }
        finally { w.Close(); dir.Delete(true); }
    }
}
