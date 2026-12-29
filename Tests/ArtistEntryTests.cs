using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PictureFrame;
using Xunit;

public class ArtistEntryTests
{
    [Fact]
    public void OnlyConfirmedFactsReachTheGallery()
    {
        var draft = new ArtistDraft();
        Assert.Null(draft.Preview());
        draft.ConfirmTitle(true);
        var first = draft.Preview()!;
        Assert.Null(first.Original);
        Assert.Null(first.Story);
        Assert.Null(first.Edition);
        Assert.Equal(IllustrationUse.Private, first.Illustration);
        draft.ConfirmStory(true);
        draft.ConfirmEdition(true);
        draft.Illustration = IllustrationUse.Listing;
        var second = draft.Preview()!;
        Assert.Equal(75, second.Edition!.Run);
        Assert.True(second.CanListIllustration(false));
        Assert.False(second.CanListIllustration(true));
        draft.Story = "Changed";
        draft.Run = "90";
        Assert.Null(draft.Preview()!.Edition);
        Assert.Null(draft.Preview()!.Story);
        Assert.NotEqual("Changed", second.Story);
        Assert.Null(first.Story);
    }

    [Theory]
    [InlineData("0", "4")]
    [InlineData("1", "-1")]
    [InlineData("1.5", "0")]
    [InlineData("10", "")]
    public void RejectInvalidCounts(string run, string proofs)
    {
        var draft = new ArtistDraft { Run = run, Proofs = proofs };
        draft.ConfirmEdition(true);
        Assert.False(draft.EditionConfirmed);
    }

    [AvaloniaFact]
    public void EditReplaceWithdrawAndReset()
    {
        var w = new CatalogWindow();
        w.Show();
        try
        {
            T Get<T>(string name) where T : Control => w.FindControl<T>(name)!;
            ArtistDesk Desk() => (ArtistDesk)Get<ContentControl>("DeskHost").Content!;
            T Field<T>(string name) where T : Control => Desk().FindControl<T>(name)!;
            void Click(Button b)
            {
                Assert.True(b.IsEffectivelyEnabled && b.IsEffectivelyVisible);
                b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            var card = Get<ArtistCard>("Discovered");
            string? Text(string name) => card.FindControl<TextBlock>(name)!.Text;
            Click(Get<Button>("AsArtist"));
            Assert.False(Field<Button>("Release").IsEnabled);
            foreach (string field in new[] { "ConfirmTitle", "ConfirmOriginal", "ConfirmStory", "ConfirmEdition" })
                Field<CheckBox>(field).IsChecked = true;
            Field<ComboBox>("Rights").SelectedIndex = 1;
            using var shot = w.CaptureRenderedFrame();
            Assert.NotNull(shot);
            if (Environment.GetEnvironmentVariable("PFS_ARTIST") is string path) shot.Save(path);
            Click(Field<Button>("Release"));
            Assert.True(card.IsEffectivelyVisible);
            Assert.Contains("ferry", Text("Story"));
            Assert.Contains("75 numbered", Text("Edition"));
            Assert.Contains("Gallery view only", Text("Credit"));
            Get<ComboBox>("Gallery").SelectedIndex = 1;
            Assert.Contains("SOUTH", Get<TextBlock>("Audience").Text);
            Click(Get<Button>("AsArtist"));
            Field<TextBox>("Story").Text = "Private draft";
            Assert.False(Field<CheckBox>("ConfirmStory").IsChecked);
            Field<CheckBox>("ConfirmEdition").IsChecked = false;
            Field<ComboBox>("Rights").SelectedIndex = 0;
            Click(Get<Button>("Back"));
            Assert.Contains("ferry", Text("Story"));
            Click(Get<Button>("AsArtist"));
            Click(Field<Button>("Release"));
            foreach (int gallery in new[] { 0, 1 })
            {
                Get<ComboBox>("Gallery").SelectedIndex = gallery;
                Assert.Null(Text("Story"));
                Assert.Null(Text("Edition"));
                Assert.Null(Text("Credit"));
                Assert.Null(card.FindControl<Border>("Picture")!.Child);
                Assert.Equal("Across the Inlet", Text("Heading"));
            }
            Click(Get<Button>("AsArtist"));
            Click(Get<Button>("Withdraw"));
            Assert.Equal(4, Get<ComboBox>("Work").ItemCount);
            Assert.Null(Text("Heading"));
            Assert.Equal("Private draft", Field<TextBox>("Story").Text);
            Click(Field<Button>("Release"));
            Assert.Equal(5, Get<ComboBox>("Work").ItemCount);
            Click(Get<Button>("AsArtist"));
            Click(Get<Button>("Erase"));
            Assert.Equal(4, Get<ComboBox>("Work").ItemCount);
            Assert.Null(Text("Heading"));
            Assert.NotEqual("Private draft", Field<TextBox>("Story").Text);
            Assert.False(Field<CheckBox>("ConfirmTitle").IsChecked);
            Click(Get<Button>("Back"));
            Get<CheckBox>("Offline").IsChecked = true;
            Assert.False(Get<Button>("AsArtist").IsEnabled);
        }
        finally { w.Close(); }

        var reopened = new CatalogWindow();
        reopened.Show();
        try
        {
            Assert.Equal(4, reopened.FindControl<ComboBox>("Work")!.ItemCount);
            Assert.False(reopened.FindControl<ArtistCard>("Discovered")!.IsEffectivelyVisible);
        }
        finally { reopened.Close(); }
    }
}
