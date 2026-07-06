using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;

namespace Mic_Sample_Demo_01.Controls;

public sealed class EdgeCard : Border
{
    public EdgeCard()
    {
        Padding = GetThicknessResource("AvecionCardPadding", new Thickness(16));
        StrokeThickness = GetDoubleResource("AvecionStrokeThin", 1);
        StrokeShape = new RoundRectangle
        {
            CornerRadius = new CornerRadius(GetDoubleResource("AvecionRadiusLg", 16))
        };

        SetDynamicResource(BackgroundProperty, "AvecionSurfaceBrush");
        SetDynamicResource(StrokeProperty, "AvecionBorderBrush");

        Shadow = new Shadow
        {
            Brush = GetBrushResource("AvecionShadowBrush", Brush.Black),
            Opacity = (float)GetDoubleResource("AvecionCardShadowOpacity", 0.12),
            Radius = (float)GetDoubleResource("AvecionCardShadowRadius", 16),
            Offset = new Point(0, GetDoubleResource("AvecionCardShadowOffsetY", 6))
        };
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

    private static Brush GetBrushResource(string key, Brush fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Brush brush)
        {
            return brush;
        }

        return fallback;
    }
}
