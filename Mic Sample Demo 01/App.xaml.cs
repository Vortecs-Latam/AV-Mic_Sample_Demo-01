using Mic_Sample_Demo_01.Pages;

namespace Mic_Sample_Demo_01;

public partial class App : Application
{
    private readonly SplashIntroPage _splashIntroPage;

    public App(SplashIntroPage splashIntroPage, IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _splashIntroPage = splashIntroPage;
        Services = serviceProvider;
    }

    public static IServiceProvider? Services { get; private set; }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(_splashIntroPage);
    }
}
