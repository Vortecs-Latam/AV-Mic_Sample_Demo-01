using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;

namespace Mic_Sample_Demo_01.Controls;

public sealed class EdgeToolbar : ContentView
{
    private readonly Label _leadingLabel;
    private readonly Label _titleLabel;
    private readonly Label _subtitleLabel;
    private readonly Button _actionButton;

    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title),
        typeof(string),
        typeof(EdgeToolbar),
        string.Empty,
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty SubtitleProperty = BindableProperty.Create(
        nameof(Subtitle),
        typeof(string),
        typeof(EdgeToolbar),
        string.Empty,
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty LeadingTextProperty = BindableProperty.Create(
        nameof(LeadingText),
        typeof(string),
        typeof(EdgeToolbar),
        string.Empty,
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty ActionTextProperty = BindableProperty.Create(
        nameof(ActionText),
        typeof(string),
        typeof(EdgeToolbar),
        string.Empty,
        propertyChanged: OnVisualPropertyChanged);

    public static readonly BindableProperty ActionCommandProperty = BindableProperty.Create(
        nameof(ActionCommand),
        typeof(ICommand),
        typeof(EdgeToolbar),
        null,
        propertyChanged: OnActionCommandChanged);

    public EdgeToolbar()
    {
        _leadingLabel = new Label
        {
            FontFamily = "OpenSansSemibold",
            FontSize = 20,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            WidthRequest = 32
        };
        _leadingLabel.SetDynamicResource(Label.TextColorProperty, "AvecionTextPrimary");

        _titleLabel = new Label
        {
            FontFamily = "OpenSansSemibold",
            FontSize = 18,
            LineBreakMode = LineBreakMode.TailTruncation
        };
        _titleLabel.SetDynamicResource(Label.TextColorProperty, "AvecionTextPrimary");

        _subtitleLabel = new Label
        {
            FontFamily = "OpenSansRegular",
            FontSize = 12,
            LineBreakMode = LineBreakMode.TailTruncation
        };
        _subtitleLabel.SetDynamicResource(Label.TextColorProperty, "AvecionTextSecondary");

        _actionButton = new Button
        {
            FontFamily = "OpenSansSemibold",
            FontSize = 13,
            HeightRequest = 36,
            MinimumWidthRequest = 76,
            Padding = new Thickness(14, 0),
            CornerRadius = 18,
            BorderWidth = 1,
            BackgroundColor = Colors.Transparent
        };
        _actionButton.SetDynamicResource(Button.TextColorProperty, "AvecionTextPrimary");
        _actionButton.SetDynamicResource(Button.BorderColorProperty, "AvecionBorder");

        var titleLayout = new VerticalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                _titleLabel,
                _subtitleLabel
            }
        };

        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            },
            ColumnSpacing = 12,
            VerticalOptions = LayoutOptions.Center
        };

        grid.Add(_leadingLabel, 0, 0);
        grid.Add(titleLayout, 1, 0);
        grid.Add(_actionButton, 2, 0);

        var border = new Border
        {
            Padding = new Thickness(16, 12),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(16)
            },
            Content = grid
        };
        border.SetDynamicResource(Border.BackgroundProperty, "AvecionSurfaceBrush");
        border.SetDynamicResource(Border.StrokeProperty, "AvecionBorderBrush");

        Content = border;
        UpdateVisualState();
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

    public string LeadingText
    {
        get => (string)GetValue(LeadingTextProperty);
        set => SetValue(LeadingTextProperty, value);
    }

    public string ActionText
    {
        get => (string)GetValue(ActionTextProperty);
        set => SetValue(ActionTextProperty, value);
    }

    public ICommand? ActionCommand
    {
        get => (ICommand?)GetValue(ActionCommandProperty);
        set => SetValue(ActionCommandProperty, value);
    }

    private static void OnVisualPropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ((EdgeToolbar)bindable).UpdateVisualState();
    }

    private static void OnActionCommandChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var toolbar = (EdgeToolbar)bindable;
        toolbar._actionButton.Command = newValue as ICommand;
    }

    private void UpdateVisualState()
    {
        _leadingLabel.Text = LeadingText;
        _leadingLabel.IsVisible = !string.IsNullOrWhiteSpace(LeadingText);

        _titleLabel.Text = Title;
        _titleLabel.IsVisible = !string.IsNullOrWhiteSpace(Title);

        _subtitleLabel.Text = Subtitle;
        _subtitleLabel.IsVisible = !string.IsNullOrWhiteSpace(Subtitle);

        _actionButton.Text = ActionText;
        _actionButton.IsVisible = !string.IsNullOrWhiteSpace(ActionText);
        _actionButton.Command = ActionCommand;
    }
}
