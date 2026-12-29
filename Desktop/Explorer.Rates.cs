using Avalonia.Automation;
using Avalonia.Controls;
using System.Globalization;
using System.Text.Json;

namespace PictureFrame;

public partial class Explorer
{
    private MaterialRates? currentRates;
    private readonly List<Func<bool>> readRows = [];
    private MaterialRates editRates = PracticeRates.Sample();

    private static bool RateError(Exception e) =>
        e is IOException or InvalidDataException or JsonException or UnauthorizedAccessException;

    private void SetupRates()
    {
        EditRates.Click += (_, _) =>
        {
            if (RateEditor.IsVisible) { RateEditor.IsVisible = false; return; }
            try { editRates = drafts.LatestRates(); }
            catch (Exception e) when (RateError(e))
            {
                DraftMessage.Text = "Cannot read the latest rates. Check the Rates folder before editing.";
                return;
            }
            readRows.Clear();
            RailRows.Children.Clear();
            BoardRows.Children.Clear();
            foreach (var item in editRates.Mouldings) AddRow(RailRows, item.Key, item.Value);
            foreach (var item in editRates.Boards) AddRow(BoardRows, item.Key, item.Value);
            Waste.Text = editRates.WastePercent.ToString(CultureInfo.InvariantCulture);
            FullSheet.IsChecked = editRates.WholeSheets;
            RateErrorText.Text = "";
            RateEditor.IsVisible = true;
        };
        CancelRates.Click += (_, _) => RateEditor.IsVisible = false;
        ApplyRates.Click += (_, _) =>
        {
            if (!ParseRate(Waste.Text, out var waste) || waste is null or > 100 || !readRows.All(read => read()))
            {
                RateErrorText.Text = "Enter a code, a cost from 0 to 9999.99 or blank, and waste from 0 to 100.";
                return;
            }
            var rates = editRates with { Saved = DateTimeOffset.UtcNow, WastePercent = waste.Value,
                WholeSheets = FullSheet.IsChecked == true };
            try { drafts.SaveRates(rates); }
            catch (Exception e) when (RateError(e))
            {
                RateErrorText.Text = "Unable to save the new rates. Existing estimates are unchanged.";
                return;
            }
            UseRates(rates, true);
        };
        RefreshRates.Click += (_, _) => LoadRates(true);
    }

    private static bool ParseRate(string? text, out decimal? amount)
    {
        amount = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (!decimal.TryParse(text.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n)
            || n > 9999.99m || n != decimal.Round(n, 2)) return false;
        amount = n;
        return true;
    }

    private void AddRow(StackPanel rows, string key, MaterialRate item)
    {
        var board = item.Width > 0;
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,110,96,76,76"), ColumnSpacing = 6 };
        void Add(Control control, int col, string label)
        {
            Grid.SetColumn(control, col);
            AutomationProperties.SetName(control, key + " " + label);
            row.Children.Add(control);
        }
        var code = new TextBox { Text = item.Code, MaxLength = 32 };
        var price = new TextBox { Text = item.Cost?.ToString("0.00", CultureInfo.InvariantCulture), Watermark = "Unknown" };
        Add(new TextBlock { Text = key, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center }, 0, "");
        Add(code, 1, "product code");
        Add(price, 2, board ? "USD per sheet" : "USD per foot");
        var width = new TextBox { Text = item.Width.ToString() };
        var height = new TextBox { Text = item.Height.ToString() };
        if (board) { Add(width, 3, "sheet width in inches"); Add(height, 4, "sheet height in inches"); }
        rows.Children.Add(row);
        readRows.Add(() =>
        {
            if (!ParseRate(price.Text, out var cost) || !int.TryParse(width.Text, out var w) ||
                !int.TryParse(height.Text, out var h)) return false;
            var updated = new MaterialRate(code.Text?.Trim() ?? "", cost, w, h);
            if (!updated.Valid || (board && w == 0)) return false;
            (board ? editRates.Boards : editRates.Mouldings)[key] = updated;
            return true;
        });
    }

    private void LoadRates(bool review)
    {
        try { UseRates(drafts.LatestRates(), review); }
        catch (Exception e) when (RateError(e))
        {
            if (!review) UseRates(null, false);
            RateLabel.Text = "Rates unavailable. Check local files.";
        }
    }

    private void UseRates(MaterialRates? rates, bool review)
    {
        RateEditor.IsVisible = false;
        currentRates = rates;
        RateLabel.Text = rates == null ? "Manual materials · earlier draft" :
            (rates.Saved == DateTimeOffset.MinValue ? "Sample costs" : $"Costs · {rates.Saved.LocalDateTime:g}") +
            (rates.WholeSheets ? " · Full sheets" : " · By area") + $" · {rates.WastePercent}% waste";
        LeftChoice.SetRates(rates, review);
        RightChoice.SetRates(rates, review);
    }
}
