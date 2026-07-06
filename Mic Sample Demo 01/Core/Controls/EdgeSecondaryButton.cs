namespace Mic_Sample_Demo_01.Controls;

public class EdgeSecondaryButton : Button
{
    public EdgeSecondaryButton()
    {
        HeightRequest = 52;
        CornerRadius = 12;
        Padding = new Thickness(18, 0);
        FontFamily = "OpenSansSemibold";
        FontSize = 16;
        BorderWidth = 1;
        BackgroundColor = Colors.Transparent;

        SetDynamicResource(TextColorProperty, "AvecionTextPrimary");
        SetDynamicResource(BorderColorProperty, "AvecionBorder");
    }
}
