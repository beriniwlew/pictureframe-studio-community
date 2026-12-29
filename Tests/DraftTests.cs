using Avalonia.VisualTree;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using PictureFrame;
using Xunit;

public class DraftTests
{
    [Fact]
    public void UnknownsAreNotFreeAndReviewHidesProfit()
    {
        var job = new Estimate(null, 50, 10, 0, 100);
        Assert.Null(job.Cost);
        Assert.Null(job.Profit);
        Assert.Equal(100m, job.Price);
        var supplied = job with { PrintCost = 0 };
        Assert.Equal(60m, supplied.Cost);
        Assert.Equal(40m, supplied.Profit);
        Assert.Equal(.4m, supplied.Margin);
        Assert.Null((supplied with { FramingCharge = 0 }).Margin);
        Assert.Null((supplied with { ReviewNeeded = true }).Profit);
        Assert.False((supplied with { Labor = -1 }).Valid);
        Assert.False((supplied with { Labor = 0.001m }).Valid);
    }

    [Fact]
    public async Task SeparateEditionsAndSkipCorruptFiles()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var folder = new DraftFolder(dir.FullName);
            var key = EditionKey.From((await new Demo().LoadAsync())[0]);
            var plan = new FramePlan("a", "b", 1, 1, 0, [], new(null, null, null, null, null));
            var draft = new FramingDraft(1, "Sample / test", DateTimeOffset.UtcNow, key, plan, plan);
            folder.Save(draft);
            folder.Save(draft with { Version = 2 });
            File.WriteAllText(Path.Combine(dir.FullName, "broken.json"), "{");
            Assert.Single(folder.Read(key, out int skipped));
            Assert.Equal(2, skipped);
            Assert.Empty(folder.Read(key with { Width = 40 }, out _));
            Assert.Empty(folder.Read(key with { Run = 400 }, out _));
        }
        finally { dir.Delete(true); }
    }

    [AvaloniaFact]
    public void ReopenBothDesignsAndKeepEarlierAmounts()
    {
        var dir = Directory.CreateTempSubdirectory();
        Explorer Start()
        {
            var window = new Explorer(new Demo(), new DraftFolder(dir.FullName));
            window.Show();
            window.FindControl<TextBox>("Query")!.Text = "SW-109";
            window.KeyPressQwerty(PhysicalKey.F6, RawInputModifiers.None);
            return window;
        }
        static T Find<T>(Control view, string id) where T : Control => view.FindControl<T>(id)!;
        static void Click(Control view, string id) =>
            Find<Button>(view, id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        static void Fill(FrameChoice view, string amount)
        {
            Find<TextBox>(view, "PrintCost").Text = "30";
            Find<TextBox>(view, "Labor").Text = amount;
            Find<TextBox>(view, "EditionPrice").Text = "100";
            Find<TextBox>(view, "Charge").Text = "150";
        }
        var w = Start();
        try
        {
            var a = Find<FrameChoice>(w, "LeftChoice");
            var b = Find<FrameChoice>(w, "RightChoice");
            Find<TextBox>(w, "DraftName").Text = "Evening";
            Fill(a, "50");
            Fill(b, "bad");
            Click(w, "SaveDraft");
            Assert.Empty(dir.GetFiles());
            Fill(b, "75.25");
            Find<ComboBox>(b, "Layers").SelectedIndex = 3;
            Assert.Contains("Check", Find<TextBlock>(b, "Profit").Text);
            Click(b, "Reviewed");
            Click(w, "SaveDraft");
            Assert.Single(dir.GetFiles());
            w.Close();
            w = Start();
            Click(w, "OpenDraft");
            a = Find<FrameChoice>(w, "LeftChoice");
            b = Find<FrameChoice>(w, "RightChoice");
            Assert.Equal("Evening", Find<TextBox>(w, "DraftName").Text);
            Assert.Equal(3, Find<ComboBox>(b, "Layers").SelectedIndex);
            Assert.Contains("$120.70", Find<TextBlock>(a, "Profit").Text);
            Assert.Contains("$94.60", Find<TextBlock>(b, "Profit").Text);
            Fill(b, "125");
            Click(w, "SaveDraft");
            Assert.Equal(2, dir.GetFiles().Length);
            Find<ComboBox>(w, "Drafts").SelectedIndex = 1;
            Click(w, "OpenDraft");
            Assert.Contains("$94.60", Find<TextBlock>(b, "Profit").Text);
            Fill(b, "10");
            Click(w, "OpenDraft");
            Assert.True(Find<StackPanel>(w, "ReplacePrompt").IsVisible);
            Click(w, "KeepPair");
            Assert.Equal("10", Find<TextBox>(b, "Labor").Text);
            Click(w, "OpenDraft");
            Click(w, "ReplacePair");
            Assert.Contains("$94.60", Find<TextBlock>(b, "Profit").Text);
            if (Environment.GetEnvironmentVariable("PFS_DRAFTS") is string path)
            {
                w.Height = 1240;
                foreach (var view in new[] { a, b })
                    view.GetVisualDescendants().OfType<Expander>().Single().IsExpanded = true;
                using var frame = w.CaptureRenderedFrame();
                frame!.Save(path);
            }
        }
        finally { w.Close(); dir.Delete(true); }
    }
}
