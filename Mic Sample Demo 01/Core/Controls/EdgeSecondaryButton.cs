using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Mic_Sample_Demo_01.Controls;

public class EdgeSecondaryButton : Button
{
    public EdgeSecondaryButton()
    {
        HeightRequest = GetDoubleResource("AvecionButtonHeight", 52);
        CornerRadius = (int)GetDoubleResource("AvecionRadiusMd", 12);
        Padding = GetThicknessResource("AvecionButtonPadding", new Thickness(18, 0));
        FontFamily = "OpenSansSemibold";
        FontSize = GetDoubleResource("AvecionFontSizeBody", 16);
        BorderWidth = GetDoubleResource("AvecionStrokeThin", 1);
        BackgroundColor = Colors.Transparent;

        SetDynamicResource(TextColorProperty, "AvecionTextPrimary");
        SetDynamicResource(BorderColorProperty, "AvecionBorder");

        Pressed += OnPressed;
        Released += OnReleased;
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == IsEnabledProperty.PropertyName)
        {
            UpdateEnabledState();
        }
    }

    protected override void OnParentSet()
    {
        base.OnParentSet();
        UpdateEnabledState();
    }

    private async void OnPressed(object? sender, EventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        await this.ScaleTo(GetDoubleResource("AvecionButtonPressedScale", 0.98), 80, Easing.CubicOut);
    }

    private async void OnReleased(object? sender, EventArgs e)
    {
        await this.ScaleTo(1, 80, Easing.CubicOut);
    }

    private void UpdateEnabledState()
    {
        Opacity = IsEnabled ? 1 : GetDoubleResource("AvecionDisabledOpacity", 0.55);
    }

    private static double GetDoubleResource(string key, double fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true)
        {
            return value switch
            {
                double doubleValue => doubleValue,
                int intValue => intValue,
                float floatValue => floatValue,
                _ => fallback
            };
        }

        return fallback;
    }

    private static Thickness GetThicknessResource(string key, Thickness fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Thickness thickness)
        {
            return thickness;
        }

        return fallback;
    }
}
