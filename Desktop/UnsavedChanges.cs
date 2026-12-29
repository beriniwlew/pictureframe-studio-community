using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace PictureFrame;

internal static class UnsavedChanges
{
    public static void Protect(Window editor, Func<bool> hasChanges)
    {
        bool confirmed = false, asking = false;
        editor.Closing += (_, e) =>
        {
            if (confirmed || !hasChanges()) return;
            e.Cancel = true;
            if (asking) return;
            asking = true;
            Dispatcher.UIThread.Post(async () =>
            {
                confirmed = await Discard(editor);
                asking = false;
                if (confirmed) editor.Close();
            });
        };
    }

    public static Task<bool> Discard(Window editor)
    {
        var dialog = new Window { Title = "Unsaved changes", Width = 410, Height = 165, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var panel = new StackPanel { Margin = new Thickness(22), Spacing = 19 };
        panel.Children.Add(new TextBlock { Text = "Discard your changes?", FontWeight = FontWeight.SemiBold, FontSize = 19 });
        var choices = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        var back = new Button { Content = "Keep editing", IsCancel = true, IsDefault = true };
        var discard = new Button { Content = "Discard changes" };
        back.Click += (_, _) => dialog.Close(false);
        discard.Click += (_, _) => dialog.Close(true);
        choices.Children.Add(back);
        choices.Children.Add(discard);
        panel.Children.Add(choices);
        dialog.Content = panel;
        dialog.Opened += (_, _) => back.Focus();
        return dialog.ShowDialog<bool>(editor);
    }
}
