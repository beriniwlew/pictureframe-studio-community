using Avalonia.Controls;

namespace PictureFrame;

public partial class GuideWindow : Window
{
    private readonly string checkpoint;
    private GuideStep current = GuideStep.Begin;
    private FileStream? lease;

    public GuideWindow() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PictureFrameStudio", "GuidedPractice"), GuideDirectory(AppContext.BaseDirectory), false) { }

    public static string GuideDirectory(string baseDirectory)
    {
        var executable = new DirectoryInfo(baseDirectory);
        var parent = executable.Parent!;
        if (executable.Name == "MacOS" && parent.Name == "Contents" &&
            parent.Parent?.Extension == ".app")
            parent = parent.Parent.Parent!;
        return Path.Combine(parent.FullName, "Guide");
    }

    public GuideWindow(string records, string guide, bool createGuide = true)
    {
        InitializeComponent();
        checkpoint = Path.Combine(guide, "Current-step.txt");
        try
        {
            if (createGuide) Directory.CreateDirectory(guide);
            lease = new FileStream(Path.Combine(guide, ".session"), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Enable.IsEnabled = false;
            Status.Text = "Checkpoint unavailable. Check the folder or another open session. Use spoken guidance.";
        }
        var folder = new DraftFolder(records) { OnPracticeStep = Report };
        Design.Click += async (_, _) => await new CounterWindow(folder).ShowDialog(this);
        PreviewLine.Click += async (_, _) =>
        {
            var window = new CounterWindow(folder);
            Problem.IsVisible = !window.TrySetup(SetupLine.Text);
            if (Problem.IsVisible)
            {
                Problem.Text = "Check all five fields in the guide. No design opened. Try 18 | 12 | Walnut | Ivory | UV";
                window.Close();
                return;
            }
            await window.ShowDialog(this);
        };
        Jobs.Click += async (_, _) => await new JobsWindow(folder).ShowDialog(this);
        Workshop.Click += async (_, _) => await new WorkshopWindow(folder.Jobs, null).ShowDialog(this);
        Enable.IsCheckedChanged += (_, _) => Report(current);
        Closed += (_, _) =>
        {
            if (lease == null) return;
            Publish(GuideStep.Offline);
            lease.Dispose();
            lease = null;
        };
        Report(current);
    }

    private void Report(GuideStep step)
    {
        current = step;
        Milestone.Text = GuideCheckpoint.Describe(step);
        if (lease != null) Publish(Enable.IsChecked == true ? step : GuideStep.Offline);
    }

    private void Publish(GuideStep step)
    {
        try
        {
            var temporary = checkpoint + "." + Guid.NewGuid().ToString("N");
            using (var writer = new StreamWriter(new FileStream(temporary, FileMode.CreateNew, FileAccess.Write)))
                writer.WriteLine(GuideCheckpoint.Describe(step));
            File.Move(temporary, checkpoint, true);
            Status.Text = step == GuideStep.Offline ? "Off. The assistant can still use the written guide." :
                "On. The file shows the last saved step. It cannot see the screen.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Status.Text = "File update failed. The step may be stale. Follow the screen together.";
        }
    }
}
