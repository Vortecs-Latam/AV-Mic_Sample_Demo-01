namespace Mic_Sample_Demo_01.Controls;

public sealed class EdgeSectionHeader : ContentView
{
    private readonly Label _titleLabel;
    private readonly Label _subtitleLabel;

    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title),
        typeof(string),
        typeof(EdgeSectionHeader),
        string.Empty,
        propertyChanged: OnTextPropertyChanged);

    public static readonly BindableProperty SubtitleProperty = BindableProperty.Create(
        nameof(Subtitle),
        typeof(string),
        typeof(EdgeSectionHeader),
        string.Empty,
        propertyChanged: OnTextPropertyChanged);

    public EdgeSectionHeader()
    {
        _titleLabel = new Label
        {
            FontFamily = "OpenSansSemibold",
            FontSize = 18
        };
        _titleLabel.SetDynamicResource(Label.TextColorProperty, "AvecionTextPrimary");

        _subtitleLabel = new Label
        {
            FontFamily = "OpenSansRegular",
            FontSize = 14
        };
        _subtitleLabel.SetDynamicResource(Label.TextColorProperty, "AvecionTextSecondary");

        Content = new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                _titleLabel,
                _subtitleLabel
            }
        };

        UpdateText();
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

    private static void OnTextPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ((EdgeSectionHeader)bindable).UpdateText();
    }

    private void UpdateText()
    {
        _titleLabel.Text = Title;
        _subtitleLabel.Text = Subtitle;
        _subtitleLabel.IsVisible = !string.IsNullOrWhiteSpace(Subtitle);
    }
}
