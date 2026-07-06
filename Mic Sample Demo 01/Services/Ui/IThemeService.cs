namespace Mic_Sample_Demo_01.Services.Ui;

public interface IThemeService
{
    AppThemeMode CurrentMode { get; }

    event Action<AppThemeMode>? ThemeChanged;

    void ApplyStoredTheme();

    void SetTheme(AppThemeMode mode);
}
