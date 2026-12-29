using Avalonia.Controls;

namespace PictureFrame;

public partial class ArtistDesk : UserControl
{
    private readonly ArtistDraft draft = new();
    public event Action<ArtistEntry>? Submitted;

    public ArtistDesk()
    {
        InitializeComponent();
        Sample.Child = new Landscape(0);
        Rights.ItemsSource = new[] { "Private", "Gallery view only", "Gallery view and online listing" };
        Rights.SelectedIndex = 0;
        Rights.SelectionChanged += (_, _) => Update();
        Bind(WorkTitle, draft.Title, ConfirmTitle);
        Bind(Original, draft.Original, ConfirmOriginal);
        Bind(Story, draft.Story, ConfirmStory);
        Bind(Material, draft.Material, ConfirmEdition);
        Bind(Sheet, draft.Sheet, ConfirmEdition);
        Bind(Run, draft.Run, ConfirmEdition);
        Bind(Proofs, draft.Proofs, ConfirmEdition);
        foreach (var check in new[] { ConfirmTitle, ConfirmOriginal, ConfirmStory, ConfirmEdition })
            check.IsCheckedChanged += (_, _) => Update();
        Release.Click += (_, _) =>
        {
            if (Release.IsEnabled && draft.Preview() is { } entry) Submitted?.Invoke(entry);
        };
        Update();
    }

    private void Bind(TextBox box, string initial, CheckBox check)
    {
        box.Text = initial;
        box.PropertyChanged += (_, e) =>
        {
            if (e.Property != TextBox.TextProperty) return;
            check.IsChecked = false;
            Update();
        };
    }

    public bool HasSnapshot { get; set; }

    public void Update()
    {
        draft.Title = WorkTitle.Text ?? "";
        draft.Original = Original.Text ?? "";
        draft.Story = Story.Text ?? "";
        draft.Material = Material.Text ?? "";
        draft.Sheet = Sheet.Text ?? "";
        draft.Run = Run.Text ?? "";
        draft.Proofs = Proofs.Text ?? "";
        draft.Illustration = (IllustrationUse)Rights.SelectedIndex;
        draft.ConfirmTitle(ConfirmTitle.IsChecked == true);
        draft.ConfirmOriginal(ConfirmOriginal.IsChecked == true);
        draft.ConfirmStory(ConfirmStory.IsChecked == true);
        draft.ConfirmEdition(ConfirmEdition.IsChecked == true);
        var entry = draft.Preview();
        Preview.Display(entry, false);
        string? error = entry == null ? "Enter and confirm a title first." :
            ConfirmOriginal.IsChecked == true && !draft.OriginalConfirmed ? "Enter original details or uncheck them." :
            ConfirmStory.IsChecked == true && !draft.StoryConfirmed ? "Enter a story or uncheck it." :
            ConfirmEdition.IsChecked == true && !draft.EditionConfirmed ?
                "Enter material, sheet size, a positive whole run and zero or more whole proofs." : null;
        Release.IsEnabled = error == null;
        Release.Content = HasSnapshot ? "Replace both practice copies" : "Show in both practice galleries";
        Message.Text = (HasSnapshot ? "The previous version stays visible until replaced or withdrawn. " : "") +
            (error ?? "Only the preview will appear in the two fictional galleries. Editing a fact clears its check.");
    }
}
