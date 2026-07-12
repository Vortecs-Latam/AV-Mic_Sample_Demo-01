using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Mic_Sample_Demo_01.Controls;

public sealed class EdgeProviderButton : EdgeSecondaryButton
{
    public static readonly BindableProperty ProviderIconSourceProperty = BindableProperty.Create(
        nameof(ProviderIconSource),
        typeof(ImageSource),
        typeof(EdgeProviderButton),
        default(ImageSource),
        propertyChanged: OnProviderIconSourceChanged);

    public static readonly BindableProperty IsLoadingProperty = BindableProperty.Create(
        nameof(IsLoading),
        typeof(bool),
        typeof(EdgeProviderButton),
        false,
        propertyChanged: OnIsLoadingChanged);

    public static readonly BindableProperty LoadingTextProperty = BindableProperty.Create(
        nameof(LoadingText),
        typeof(string),
        typeof(EdgeProviderButton),
        "Signing in...");

    private string? _normalText;

    public EdgeProviderButton()
    {
        HorizontalOptions = LayoutOptions.Fill;
        Margin = new Thickness(10, 0);
        HeightRequest = 54;
        FontSize = 15;
        BorderWidth = 1;
        Padding = new Thickness(18, 0);
        ContentLayout = new Button.ButtonContentLayout(
            Button.ButtonContentLayout.ImagePosition.Left,
            12);

        this.SetAppThemeColor(
            BackgroundColorProperty,
            Color.FromArgb("#EEF4FF"),
            Color.FromArgb("#18213A"));

        this.SetAppThemeColor(
            BorderColorProperty,
            Color.FromArgb("#C9D7F0"),
            Color.FromArgb("#35405F"));

        this.SetAppThemeColor(
            TextColorProperty,
            Color.FromArgb("#172033"),
            Colors.White);
    }

    public ImageSource? ProviderIconSource
    {
        get => (ImageSource?)GetValue(ProviderIconSourceProperty);
        set => SetValue(ProviderIconSourceProperty, value);
    }

    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    public string LoadingText
    {
        get => (string)GetValue(LoadingTextProperty);
        set => SetValue(LoadingTextProperty, value);
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == TextProperty.PropertyName && !IsLoading)
        {
            _normalText = Text;
        }
    }

    private static void OnProviderIconSourceChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is EdgeProviderButton button)
        {
            button.ImageSource = newValue as ImageSource;
        }
    }

    private static void OnIsLoadingChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is EdgeProviderButton button)
        {
            button.UpdateLoadingState();
        }
    }

    private void UpdateLoadingState()
    {
        if (IsLoading)
        {
            _normalText ??= Text;
            Text = LoadingText;
            IsEnabled = false;
            return;
        }

        Text = _normalText;
        IsEnabled = true;
    }
}
