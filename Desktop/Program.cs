using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace PictureFrame;

public class App : Application
{
    [STAThread]
    public static void Main(string[] args) => AppBuilder.Configure<App>()
        .UsePlatformDetect().WithInterFont().StartWithClassicDesktopLifetime(args);

    public override void Initialize()
    {
        RequestedThemeVariant = ThemeVariant.Light;
        Styles.Add(new FluentTheme());
        Avalonia.Input.InputElement.KeyDownEvent.AddClassHandler<Avalonia.Controls.Window>(async (owner, e) =>
        {
            if (e.Key != Avalonia.Input.Key.F1 || owner is GlossaryWindow) return;
            e.Handled = true;
            await new GlossaryWindow().ShowDialog(owner);
        });
        Resources["SystemAccentColor"] = Avalonia.Media.Color.Parse("#236B61");
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = desktop.Args?.Contains("--copies") == true ? new HoldPractice(false, CopyJournal.Local())
                : desktop.Args?.Contains("--materials") == true ? new MaterialsWindow()
                : desktop.Args?.Contains("--guided") == true ? new GuideWindow()
                : desktop.Args?.Contains("--workshop") == true ? new WorkshopWindow()
                : desktop.Args?.Contains("--jobs") == true ? new JobsWindow()
                : desktop.Args?.Contains("--campaign") == true ? new CampaignWindow()
                : desktop.Args?.Contains("--performance") == true ? new PerformanceWindow()
                : desktop.Args?.Contains("--pricing") == true ? new PricingWindow()
                : desktop.Args?.Contains("--counter") == true
                ? new CounterWindow(DraftFolder.Local()) : desktop.Args?.Contains("--explorer") == true
                ? new Explorer() : new WorkspaceWindow();
        base.OnFrameworkInitializationCompleted();
    }
}
