using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using PictureFrame;
using Xunit;

public partial class JobTests
{
    [Fact]
    public void PackagedGuideStaysOutsideTheApplication()
    {
        var expected = Path.Combine(dir.FullName, "Guide");
        Assert.Equal(expected, GuideWindow.GuideDirectory(Path.Combine(dir.FullName, "app")));
        Assert.Equal(expected, GuideWindow.GuideDirectory(
            Path.Combine(dir.FullName, "PictureFrame Studio.app", "Contents", "MacOS")));
    }

    [AvaloniaFact]
    public void GuidedDesignRequiresOptInAndResetsOnClose()
    {
        var guide = Path.Combine(dir.FullName, "Guide");
        var checkpoint = Path.Combine(guide, "Current-step.txt");
        void Expect(GuideStep step) => Assert.Equal(GuideCheckpoint.Describe(step), File.ReadAllText(checkpoint).Trim());
        static void Click(Window w, string name) => w.FindControl<Button>(name)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var window = new GuideWindow(Path.Combine(dir.FullName, "Records"), guide);
        window.Show();
        try
        {
            Expect(GuideStep.Offline);
            if (Environment.GetEnvironmentVariable("PFS_GUIDE") is string path)
            {
                using var image = window.CaptureRenderedFrame();
                image!.Save(Path.Combine(path, "guide.png"));
            }
            var enable = window.FindControl<CheckBox>("Enable")!;
            enable.IsChecked = true;
            Expect(GuideStep.Begin);
            var line = window.FindControl<TextBox>("SetupLine")!;
            line.Text = "18 | 12 | Walnut | Ivory | UV | save";
            Click(window, "PreviewLine");
            Assert.Empty(window.OwnedWindows);
            line.Text = "18 1/2 | 12 | Black ash | Ivory | Regular";
            Click(window, "PreviewLine");
            Expect(GuideStep.Begin);
            var design = Assert.IsType<CounterWindow>(Assert.Single(window.OwnedWindows));
            Assert.Equal("18 1/2", design.FindControl<TextBox>("OpeningWidth")!.Text);
            Assert.Contains("Black ash", design.FindControl<ComboBox>("Profile")!.SelectedItem!.ToString());
            Assert.Equal(1, design.FindControl<ComboBox>("Package")!.SelectedIndex);
            Assert.Equal(0, design.FindControl<ComboBox>("Glass")!.SelectedIndex);
            Assert.False(design.FindControl<Button>("ReviewJob")!.IsVisible);
            Click(design, "SaveDesign");
            Expect(GuideStep.Saved);
            design.Close();
            enable.IsChecked = false;
            Expect(GuideStep.Offline);
            enable.IsChecked = true;
            Expect(GuideStep.Saved);
        }
        finally { window.Close(); }
        Expect(GuideStep.Offline);
    }

    [Fact]
    public void CheckpointRejectsUnrecognizedText()
    {
        var file = Path.Combine(dir.FullName, "checkpoint");
        foreach (var text in new[] { "BLUE-14", GuideCheckpoint.Describe(GuideStep.Saved) + "\nExtra content", new string('x', 400) })
        {
            File.WriteAllText(file, text);
            Assert.Equal(GuideCheckpoint.Describe(GuideStep.Offline), GuideCheckpoint.Read(file));
        }
    }

    [Fact]
    public void OnlyCommittedPracticeActionsProduceMilestones()
    {
        var steps = new List<GuideStep>();
        var store = new DraftFolder(dir.FullName) { OnPracticeStep = steps.Add }.Jobs;
        var request = Create();
        Assert.Throws<InvalidDataException>(() => store.Accept(request with { Alias = "" }));
        var job = store.Accept(request);
        store.Record(Receipt(job) with { Location = IntakePlace.Workshop });
        Assert.Equal(new[] { GuideStep.Accepted, GuideStep.CheckMaterials }, steps);
    }

    [Theory]
    [InlineData(false, GuideStep.Ask)]
    [InlineData(true, GuideStep.Counter)]
    public void CounterCheckpointRequiresPassedInspection(bool passed, GuideStep expected)
    {
        var job = AtWorkshop();
        if (passed)
        {
            Folder.Jobs.Prepare(Check(job));
            Do(job, WorkAction.Start, WorkAction.Finish, WorkAction.Pass);
        }
        var steps = new List<GuideStep>();
        var store = new DraftFolder(dir.FullName) { OnPracticeStep = steps.Add }.Jobs;
        store.Record(Receipt(job) with { Version = Item(job).Intake.State.Version,
            Action = IntakeAction.Move, Condition = null, Location = IntakePlace.Counter });
        Assert.Equal(expected, Assert.Single(steps));
    }
}
