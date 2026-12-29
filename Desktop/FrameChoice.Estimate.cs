using System.Globalization;
using Avalonia.Controls;

namespace PictureFrame;

public partial class FrameChoice
{
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");
    private bool needsReview;
    internal event Action? Edited;
    private TextBox[] Amounts => [PrintCost, Materials, Labor, EditionPrice, Charge];

    private void SetupEstimate()
    {
        foreach (var field in Amounts)
            field.PropertyChanged += (_, e) =>
            {
                if (e.Property == TextBox.TextProperty && !updating) ShowEstimate();
            };
        Reviewed.Click += (_, _) => { needsReview = false; ShowEstimate(); };
    }

    private Estimate? ReadEstimate()
    {
        var values = new decimal?[5];
        var fields = Amounts;
        for (int i = 0; i < fields.Length; i++)
        {
            var text = fields[i].Text?.Trim();
            if (string.IsNullOrEmpty(text)) continue;
            if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, Us, out var amount)) return null;
            values[i] = amount;
        }
        var estimate = new Estimate(values[0], values[1], values[2], values[3], values[4], needsReview);
        return estimate.Valid ? estimate : null;
    }

    private void ShowEstimate()
    {
        static string Money(decimal? n) => n?.ToString("C2", Us) ?? "—";
        Edited?.Invoke();
        var e = ReadEstimate();
        Reviewed.IsVisible = needsReview && e is not null;
        Totals.Text = e is null ? "Enter USD amounts from 0 to 999999.99." :
            $"Cost {Money(e.Cost)}    Price {Money(e.Price)}";
        Profit.Text = e is null ? "Use a decimal point and up to two decimal places." :
            needsReview ? "Frame changed. Check this estimate." :
            e.Profit == null ? "Blank amounts are unknown. Use 0 if none." :
            $"Gross profit {Money(e.Profit)}    Margin {e.Margin?.ToString("P1", Us) ?? "—"}";
    }

    private void SetAmounts(Estimate estimate)
    {
        updating = true;
        needsReview = estimate.ReviewNeeded;
        decimal?[] values = [estimate.PrintCost, estimate.Materials, estimate.Labor,
            estimate.EditionPrice, estimate.FramingCharge];
        var fields = Amounts;
        for (int i = 0; i < values.Length; i++) fields[i].Text = values[i]?.ToString("0.00", Us);
        updating = false;
        RefreshMaterials(false);
    }

    internal FramePlan? CapturePlan()
    {
        if (StylesList.SelectedItem is not Sample preset || Moulding.SelectedItem is not string finish ||
            Rail.SelectedItem is not Inches rail || MatWidth.SelectedItem is not Inches mat ||
            ReadEstimate() is not Estimate estimate) return null;
        return new(preset.Name, finish, rail.Value, mat.Value, Layers.SelectedIndex,
            mats.Select(m => ((Finish)m.SelectedItem!).Hex).ToArray(), estimate);
    }

    internal bool Supports(FramePlan plan) =>
        plan.Layers is >= 0 and <= 3 && plan.Colors.Length == 3 && plan.Estimate.Valid &&
        StylesList.Items.Cast<Sample>().Any(s => s.Name == plan.Preset) &&
        StylesList.Items.Cast<Sample>().Any(s => s.Name == plan.Finish) &&
        Rail.Items.Contains(new Inches(plan.Rail)) && MatWidth.Items.Contains(new Inches(plan.MatWidth)) &&
        plan.Colors.All(color => mats[0].Items.Cast<Finish>().Any(f => f.Hex == color));

    internal void RestorePlan(FramePlan plan)
    {
        StylesList.SelectedItem = StylesList.Items.Cast<Sample>().Single(s => s.Name == plan.Preset);
        updating = true;
        Moulding.SelectedItem = plan.Finish;
        Rail.SelectedItem = new Inches(plan.Rail);
        MatWidth.SelectedItem = new Inches(plan.MatWidth);
        Layers.SelectedIndex = plan.Layers;
        for (int i = 0; i < mats.Length; i++)
            mats[i].SelectedItem = mats[i].Items.Cast<Finish>().Single(f => f.Hex == plan.Colors[i]);
        updating = false;
        Draw();
        SetAmounts(plan.Estimate);
    }
}
