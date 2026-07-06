using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace Mic_Sample_Demo_01.Services.Ui;

public sealed class ThemeService : IThemeService
{
    private const string ThemeModeKey = "avecion_theme_mode";

    public event Action<AppThemeMode>? ThemeChanged;

    public AppThemeMode CurrentMode { get; private set; } = AppThemeMode.System;

    public void ApplyStoredTheme()
    {
        var savedValue = Preferences.Default.Get(ThemeModeKey, AppThemeMode.System.ToString());

        if (!Enum.TryParse(savedValue, ignoreCase: true, out AppThemeMode savedMode))
        {
            savedMode = AppThemeMode.System;
        }

        ApplyTheme(savedMode, persist: false, notify: false);
    }

    public void SetTheme(AppThemeMode mode)
    {
        ApplyTheme(mode, persist: true, notify: true);
    }

    private void ApplyTheme(AppThemeMode mode, bool persist, bool notify)
    {
        CurrentMode = mode;

        if (persist)
        {
            Preferences.Default.Set(ThemeModeKey, mode.ToString());
        }

        var applicationTheme = mode switch
        {
            AppThemeMode.Light => AppTheme.Light,
            AppThemeMode.Dark => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (Application.Current is not null)
            {
                Application.Current.UserAppTheme = applicationTheme;
            }

            if (notify)
            {
                ThemeChanged?.Invoke(mode);
            }
        });
    }
}
