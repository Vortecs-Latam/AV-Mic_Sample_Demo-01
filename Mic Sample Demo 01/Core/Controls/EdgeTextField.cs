using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;

namespace Mic_Sample_Demo_01.Controls;

public class EdgeTextField : ContentView
{
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text),
        typeof(string),
        typeof(EdgeTextField),
        string.Empty,
        BindingMode.TwoWay);

    public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(
        nameof(Placeholder),
        typeof(string),
        typeof(EdgeTextField),
        string.Empty);

    public static readonly BindableProperty IsPasswordProperty = BindableProperty.Create(
        nameof(IsPassword),
        typeof(bool),
        typeof(EdgeTextField),
        false);

    public static readonly BindableProperty KeyboardProperty = BindableProperty.Create(
        nameof(Keyboard),
        typeof(Keyboard),
        typeof(EdgeTextField),
        Keyboard.Default);

    public static readonly BindableProperty ReturnTypeProperty = BindableProperty.Create(
        nameof(ReturnType),
        typeof(ReturnType),
        typeof(EdgeTextField),
        ReturnType.Default);

    public EdgeTextField()
    {
        HeightRequest = 52;
        Margin = new Thickness(8, 0);
        var entry = new Entry
        {
            BackgroundColor = Colors.Transparent,
            FontFamily = "OpenSansRegular",
            FontSize = 16,
            Margin = new Thickness(14, 0),
            ClearButtonVisibility = ClearButtonVisibility.WhileEditing
        };

        entry.HandlerChanged += (_, _) =>
        {
#if WINDOWS
    if (entry.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.TextBox textBox)
    {
        void RemoveNativeChrome()
        {
            textBox.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
            textBox.Background = null;
        }

        RemoveNativeChrome();

        textBox.GotFocus += (_, _) => RemoveNativeChrome();
        textBox.LostFocus += (_, _) => RemoveNativeChrome();
    }
#endif
        };

        entry.SetBinding(
            Entry.TextProperty,
            new Binding(
                nameof(Text),
                source: this,
                mode: BindingMode.TwoWay));

        entry.SetBinding(
            Entry.PlaceholderProperty,
            new Binding(nameof(Placeholder), source: this));

        entry.SetBinding(
            Entry.IsPasswordProperty,
            new Binding(nameof(IsPassword), source: this));

        entry.SetBinding(
            Entry.KeyboardProperty,
            new Binding(nameof(Keyboard), source: this));

        entry.SetBinding(
            Entry.ReturnTypeProperty,
            new Binding(nameof(ReturnType), source: this));

        entry.SetDynamicResource(
            Entry.TextColorProperty,
            "AvecionTextPrimary");

        entry.SetDynamicResource(
            Entry.PlaceholderColorProperty,
            "AvecionTextMuted");

        var border = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(12)
            },
            Content = entry
        };

        border.SetDynamicResource(Border.BackgroundProperty, "AvecionSurfaceBrush");
        border.SetDynamicResource(Border.StrokeProperty, "AvecionBorderBrush");

        Content = border;
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public bool IsPassword
    {
        get => (bool)GetValue(IsPasswordProperty);
        set => SetValue(IsPasswordProperty, value);
    }

    public Keyboard Keyboard
    {
        get => (Keyboard)GetValue(KeyboardProperty);
        set => SetValue(KeyboardProperty, value);
    }

    public ReturnType ReturnType
    {
        get => (ReturnType)GetValue(ReturnTypeProperty);
        set => SetValue(ReturnTypeProperty, value);
    }
}
