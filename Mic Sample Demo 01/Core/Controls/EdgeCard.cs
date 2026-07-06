using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;

namespace Mic_Sample_Demo_01.Controls;

public sealed class EdgeCard : Border
{
    public EdgeCard()
    {
        Padding = new Thickness(16);
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle
        {
            CornerRadius = new CornerRadius(16)
        };

        SetDynamicResource(BackgroundProperty, "AvecionSurfaceBrush");
        SetDynamicResource(StrokeProperty, "AvecionBorderBrush");

        Shadow = new Shadow
        {
            Brush = Colors.Black,
            Opacity = 0.12f,
            Radius = 16,
            Offset = new Point(0, 6)
        };
    }
}
