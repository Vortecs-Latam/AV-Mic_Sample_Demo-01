using Microsoft.Maui.Controls.Shapes;

namespace Mic_Sample_Demo_01.Controls;

public enum EdgeStatusKind
{
    Neutral,
    Ready,
    Recording,
    Processing,
    Success,
    Warning,
    Error
}

public sealed class EdgeStatusChip : ContentView
{
    private readonly Ellipse _dot;
    private readonly Label _label;

    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text),
        typeof(string),
        typeof(EdgeStatusChip),
        string.Empty,
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty StatusKindProperty = BindableProperty.Create(
        nameof(StatusKind),
        typeof(EdgeStatusKind),
        typeof(EdgeStatusChip),
        EdgeStatusKind.Neutral,
        propertyChanged: OnVisualPropertyChanged);

    public EdgeStatusChip()
    {
        Padding = new Thickness(10, 6);

        _dot = new Ellipse
        {
            WidthRequest = 8,
            HeightRequest = 8,
            VerticalOptions = LayoutOptions.Center
        };

        _label = new Label
        {
            FontFamily = "OpenSansSemibold",
            FontSize = 12,
            VerticalOptions = LayoutOptions.Center
        };
        _label.SetDynamicResource(Label.TextColorProperty, "AvecionTextPrimary");

        var layout = new HorizontalStackLayout
        {
            Spacing = 7,
            Children =
            {
                _dot,
                _label
            }
        };

        var border = new Border
        {
            Padding = Padding,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(999)
            },
            Content = layout
        };

        border.SetDynamicResource(Border.BackgroundProperty, "AvecionSurfaceElevatedBrush");
        border.SetDynamicResource(Border.StrokeProperty, "AvecionBorderBrush");

        Content = border;
        UpdateVisualState();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public EdgeStatusKind StatusKind
    {
        get => (EdgeStatusKind)GetValue(StatusKindProperty);
        set => SetValue(StatusKindProperty, value);
    }

    private static void OnVisualPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ((EdgeStatusChip)bindable).UpdateVisualState();
    }

    private void UpdateVisualState()
    {
        _label.Text = Text;
        IsVisible = !string.IsNullOrWhiteSpace(Text);

        _dot.Fill = StatusKind switch
        {
            EdgeStatusKind.Ready => GetBrushResource("AvecionAccentBlueBrush", Colors.DeepSkyBlue),
            EdgeStatusKind.Recording => GetBrushResource("AvecionErrorBrush", Colors.Red),
            EdgeStatusKind.Processing => GetBrushResource("AvecionPrimaryBrush", Colors.Purple),
            EdgeStatusKind.Success => GetBrushResource("AvecionSuccessBrush", Colors.Green),
            EdgeStatusKind.Warning => GetBrushResource("AvecionWarningBrush", Colors.Orange),
            EdgeStatusKind.Error => GetBrushResource("AvecionErrorBrush", Colors.Red),
            _ => GetBrushResource("AvecionTextMutedBrush", Colors.Gray)
        };
    }

    private static Brush GetBrushResource(string key, Color fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Brush brush)
        {
            return brush;
        }

        return new SolidColorBrush(fallback);
    }
}
