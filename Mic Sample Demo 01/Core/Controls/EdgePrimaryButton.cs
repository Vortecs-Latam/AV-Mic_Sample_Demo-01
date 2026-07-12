using Mic_Sample_Demo_01.Services.Ui;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Mic_Sample_Demo_01.Controls;

public sealed class EdgePrimaryButton : Button
{
    private IThemeService? _themeService;

    public EdgePrimaryButton()
    {
        Margin = GetThicknessResource("AvecionControlHorizontalMargin", new Thickness(8, 0));
        HeightRequest = GetDoubleResource("AvecionButtonHeight", 52);
        CornerRadius = (int)GetDoubleResource("AvecionRadiusMd", 12);
        Padding = GetThicknessResource("AvecionButtonPadding", new Thickness(18, 0));
        FontFamily = "OpenSansSemibold";
        FontSize = GetDoubleResource("AvecionFontSizeBody", 16);
        BorderWidth = 0;

        ApplyGradient();
        SetDynamicResource(TextColorProperty, "AvecionPrimaryButtonTextColor");

        Pressed += OnPressed;
        Released += OnReleased;
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();

        _themeService ??= Handler?.MauiContext?.Services.GetService<IThemeService>();

        if (_themeService is not null)
        {
            _themeService.ThemeChanged -= OnThemeChanged;
            _themeService.ThemeChanged += OnThemeChanged;
        }

        ApplyGradient();
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == IsEnabledProperty.PropertyName)
        {
            UpdateEnabledState();
        }
    }

    protected override void OnParentSet()
    {
        base.OnParentSet();

        if (Parent is null && _themeService is not null)
        {
            _themeService.ThemeChanged -= OnThemeChanged;
        }

        UpdateEnabledState();
    }

    private void OnThemeChanged(AppThemeMode mode)
    {
        MainThread.BeginInvokeOnMainThread(ApplyGradient);
    }

    private void ApplyGradient()
    {
        var isDark = Application.Current?.RequestedTheme == AppTheme.Dark;

        Background = isDark
            ? CreateDarkGradient()
            : CreateLightGradient();
    }

    private static LinearGradientBrush CreateDarkGradient()
    {
        return new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0),
            GradientStops =
            {
                new GradientStop(Color.FromArgb("#8B5CFF"), 0),
                new GradientStop(Color.FromArgb("#00E5FF"), 1)
            }
        };
    }

    private static LinearGradientBrush CreateLightGradient()
    {
        return new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0),
            GradientStops =
            {
                new GradientStop(Color.FromArgb("#6E5CFF"), 0),
                new GradientStop(Color.FromArgb("#00B8E6"), 1)
            }
        };
    }

    private async void OnPressed(object? sender, EventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        await this.ScaleTo(GetDoubleResource("AvecionButtonPressedScale", 0.98), 80, Easing.CubicOut);
    }

    private async void OnReleased(object? sender, EventArgs e)
    {
        await this.ScaleTo(1, 80, Easing.CubicOut);
    }

    private void UpdateEnabledState()
    {
        Opacity = IsEnabled ? 1 : GetDoubleResource("AvecionDisabledOpacity", 0.55);
    }

    private static double GetDoubleResource(string key, double fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true)
        {
            return value switch
            {
                double doubleValue => doubleValue,
                int intValue => intValue,
                float floatValue => floatValue,
                _ => fallback
            };
        }

        return fallback;
    }

    private static Thickness GetThicknessResource(string key, Thickness fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Thickness thickness)
        {
            return thickness;
        }

        return fallback;
    }
}
