using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;

namespace Mic_Sample_Demo_01.Controls;

/// <summary>
/// Login-specific card treatment. It intentionally stays separate from EdgeCard
/// so dashboard and content cards keep their existing dimensions and shadow.
/// </summary>
public sealed class EdgeLoginCard : Border
{
    public EdgeLoginCard()
    {
        MaximumWidthRequest = GetDoubleResource("AvecionLoginCardMaxWidth", 400);
        HorizontalOptions = LayoutOptions.Center;
        VerticalOptions = LayoutOptions.Center;
        Padding = GetThicknessResource(
            "AvecionLoginCardPadding",
            new Thickness(24, 28));
        StrokeThickness = GetDoubleResource("AvecionLoginCardStroke", 1);
        StrokeShape = new RoundRectangle
        {
            CornerRadius = new CornerRadius(
                GetDoubleResource("AvecionLoginCardRadius", 24))
        };

        SetDynamicResource(BackgroundProperty, "AvecionSurfaceBrush");
        SetDynamicResource(StrokeProperty, "AvecionBorderBrush");

        Shadow = new Shadow
        {
            Brush = Brush.Black,
            Opacity = (float)GetDoubleResource("AvecionLoginCardShadowOpacity", 0.22),
            Radius = (float)GetDoubleResource("AvecionLoginCardShadowRadius", 28),
            Offset = new Point(
                0,
                GetDoubleResource("AvecionLoginCardShadowOffsetY", 10))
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
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true &&
            value is Thickness thickness)
        {
            return thickness;
        }

        return fallback;
    }
}
