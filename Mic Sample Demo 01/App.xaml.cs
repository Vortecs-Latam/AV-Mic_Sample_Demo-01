using Mic_Sample_Demo_01.Pages;
using Mic_Sample_Demo_01.Services.Ui;

namespace Mic_Sample_Demo_01;

public partial class App : Application
{
    private readonly SplashIntroPage _splashIntroPage;

    public App(SplashIntroPage splashIntroPage, IServiceProvider serviceProvider, IThemeService themeService)
    {
        InitializeComponent();
        themeService.ApplyStoredTheme();
        _splashIntroPage = splashIntroPage;
        Services = serviceProvider;
    }

    public static IServiceProvider? Services { get; private set; }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(_splashIntroPage);
    }
}
