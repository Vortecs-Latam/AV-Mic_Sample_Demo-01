namespace Mic_Sample_Demo_01.Controls;

public sealed class EdgePageHeader : ContentView
{
    private readonly Label _titleLabel;
    private readonly Label _subtitleLabel;

    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title),
        typeof(string),
        typeof(EdgePageHeader),
        string.Empty,
        propertyChanged: OnTextPropertyChanged);

    public static readonly BindableProperty SubtitleProperty = BindableProperty.Create(
        nameof(Subtitle),
        typeof(string),
        typeof(EdgePageHeader),
        string.Empty,
        propertyChanged: OnTextPropertyChanged);

    public static readonly BindableProperty HeaderHorizontalTextAlignmentProperty = BindableProperty.Create(
        nameof(HeaderHorizontalTextAlignment),
        typeof(TextAlignment),
        typeof(EdgePageHeader),
        TextAlignment.Center,
        propertyChanged: OnHeaderHorizontalTextAlignmentChanged);

    public EdgePageHeader()
    {
        _titleLabel = new Label
        {
            FontFamily = "OpenSansSemibold",
            FontSize = 28,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center
        };
        _titleLabel.SetDynamicResource(Label.TextColorProperty, "AvecionTextPrimary");

        _subtitleLabel = new Label
        {
            FontFamily = "OpenSansRegular",
            FontSize = 14,
            HorizontalTextAlignment = TextAlignment.Center
        };
        _subtitleLabel.SetDynamicResource(Label.TextColorProperty, "AvecionTextSecondary");

        Content = new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                _titleLabel,
                _subtitleLabel
            }
        };

        UpdateText();
        UpdateAlignment();
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public TextAlignment HeaderHorizontalTextAlignment
    {
        get => (TextAlignment)GetValue(HeaderHorizontalTextAlignmentProperty);
        set => SetValue(HeaderHorizontalTextAlignmentProperty, value);
    }

    private static void OnTextPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ((EdgePageHeader)bindable).UpdateText();
    }

    private static void OnHeaderHorizontalTextAlignmentChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ((EdgePageHeader)bindable).UpdateAlignment();
    }

    private void UpdateText()
    {
        _titleLabel.Text = Title;
        _subtitleLabel.Text = Subtitle;
        _subtitleLabel.IsVisible = !string.IsNullOrWhiteSpace(Subtitle);
    }

    private void UpdateAlignment()
    {
        _titleLabel.HorizontalTextAlignment = HeaderHorizontalTextAlignment;
        _subtitleLabel.HorizontalTextAlignment = HeaderHorizontalTextAlignment;
    }
}
