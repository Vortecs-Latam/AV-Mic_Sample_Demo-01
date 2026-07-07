namespace Mic_Sample_Demo_01.Controls;

public sealed class EdgeDivider : ContentView
{
    private readonly Label _label;

    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text),
        typeof(string),
        typeof(EdgeDivider),
        string.Empty,
        propertyChanged: OnTextPropertyChanged);

    public EdgeDivider()
    {
        var leftLine = CreateLine();
        var rightLine = CreateLine();

        _label = new Label
        {
            FontFamily = "OpenSansSemibold",
            FontSize = 12,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            Padding = new Thickness(4, 0)
        };
        _label.SetDynamicResource(Label.TextColorProperty, "AvecionTextMuted");

        Content = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 12,
            Children =
            {
                leftLine,
                _label,
                rightLine
            }
        };

        Grid.SetColumn(leftLine, 0);
        Grid.SetColumn(_label, 1);
        Grid.SetColumn(rightLine, 2);

        UpdateText();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    private static Border CreateLine()
    {
        var line = new Border
        {
            HeightRequest = 1,
            StrokeThickness = 0,
            VerticalOptions = LayoutOptions.Center
        };
        line.SetDynamicResource(Border.BackgroundProperty, "AvecionBorderBrush");

        return line;
    }

    private static void OnTextPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ((EdgeDivider)bindable).UpdateText();
    }

    private void UpdateText()
    {
        _label.Text = Text;
        _label.IsVisible = !string.IsNullOrWhiteSpace(Text);
    }
}
