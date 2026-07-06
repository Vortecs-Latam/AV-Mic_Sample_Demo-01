namespace Mic_Sample_Demo_01.Controls;

public sealed class EdgePrimaryButton : Button
{
    public EdgePrimaryButton()
    {
        HeightRequest = 52;
        CornerRadius = 12;
        Padding = new Thickness(18, 0);
        FontFamily = "OpenSansSemibold";
        FontSize = 16;
        TextColor = Colors.White;
        BorderWidth = 0;

        SetDynamicResource(BackgroundProperty, "AvecionPrimaryGradientBrush");
    }
}
