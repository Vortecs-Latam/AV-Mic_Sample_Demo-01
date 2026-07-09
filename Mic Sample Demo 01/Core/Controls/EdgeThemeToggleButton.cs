using Mic_Sample_Demo_01.Services.Ui;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Mic_Sample_Demo_01.Controls;

public sealed class EdgeThemeToggleButton : EdgeSecondaryButton
{
    private IThemeService? _themeService;

    public EdgeThemeToggleButton()
    {
        WidthRequest = 44;
        HeightRequest = 44;
        MinimumWidthRequest = 44;
        MinimumHeightRequest = 44;
        Padding = 0;
        FontSize = 18;
        Text = "☾";

        Clicked += OnClicked;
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

        UpdateText();
    }

    protected override void OnParentSet()
    {
        base.OnParentSet();

        if (Parent is null && _themeService is not null)
        {
            _themeService.ThemeChanged -= OnThemeChanged;
        }
    }

    private void OnClicked(object? sender, EventArgs e)
    {
        if (_themeService is null)
        {
            return;
        }

        var currentTheme = Application.Current?.RequestedTheme ?? AppTheme.Light;

        var nextMode = currentTheme == AppTheme.Dark
            ? AppThemeMode.Light
            : AppThemeMode.Dark;

        _themeService.SetTheme(nextMode);

        UpdateText();
    }

    private void OnThemeChanged(AppThemeMode mode)
    {
        MainThread.BeginInvokeOnMainThread(UpdateText);
    }

    private void UpdateText()
    {
        var currentTheme = Application.Current?.RequestedTheme ?? AppTheme.Light;

        if (currentTheme == AppTheme.Dark)
        {
            Text = "☀";
            TextColor = Colors.White;
        }
        else
        {
            Text = "☾";
            TextColor = Colors.Black;
        }
    }
}