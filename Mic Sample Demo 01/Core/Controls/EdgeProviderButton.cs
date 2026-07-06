using Microsoft.Maui.Controls;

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
        HeightRequest = 48;
        FontSize = 15;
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
        if (bindable is not EdgeProviderButton button)
        {
            return;
        }

        button.ImageSource = newValue as ImageSource;
    }

    private static void OnIsLoadingChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not EdgeProviderButton button)
        {
            return;
        }

        button.UpdateLoadingState();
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
