namespace PictureFrame;

public partial class FrameChoice
{
    private MaterialRates? rates;

    internal void SetRates(MaterialRates? value, bool review)
    {
        rates = value;
        Materials.IsReadOnly = rates != null;
        RefreshMaterials(review);
    }

    private void RefreshMaterials(bool review)
    {
        if (review && Amounts.Any(box => (rates == null || box != Materials) &&
            !string.IsNullOrWhiteSpace(box.Text))) needsReview = true;

        MaterialSummary.IsVisible = Breakdown.IsVisible = rates != null;
        if (rates != null && StylesList.SelectedItem is Sample sample &&
            Moulding.SelectedItem is string finish && Rail.SelectedItem is Inches rail &&
            MatWidth.SelectedItem is Inches mat && Layers.SelectedIndex >= 0)
        {
            var layout = new FrameLayout(sample.Width, sample.Height, rail.Value, mat.Value, Layers.SelectedIndex);
            var names = mats.Take(layout.Layers).Select(m => ((Finish)m.SelectedItem!).Name).ToArray();
            var cost = rates.Calculate(layout, finish, names);
            updating = true;
            Materials.Text = cost.Total?.ToString("0.00", Us);
            updating = false;
            static string Money(decimal? value) => value?.ToString("C2", Us) ?? "missing cost";
            MaterialSummary.Text = cost.Mats.Any(m => !m.Fits) ? "Materials — sheet too small" :
                $"Materials · {Money(cost.Total)}";
            var lines = new List<string>
            {
                $"{finish} {cost.Rail.Code} · {cost.Feet:0.###} ft × {Money(cost.Rail.Cost)} = {Money(cost.RailCost)}"
            };
            if (names.Length > 0) lines.Add($"Mat blanks · {cost.Width:0.##} × {cost.Height:0.##} in");
            for (var i = 0; i < names.Length; i++)
            {
                var layer = cost.Mats[i];
                var board = layer.Board;
                var detail = layer.Fits
                    ? $"{layer.Share.ToString("P1", Us)} of {Money(board.Cost)} = {Money(layer.Amount)}"
                    : $"{board.Width} × {board.Height} in sheet too small";
                lines.Add($"{i + 1}. {names[i]} {board.Code} · {detail}");
            }
            Breakdown.Text = string.Join(Environment.NewLine, lines);
        }
        ShowEstimate();
    }
}
