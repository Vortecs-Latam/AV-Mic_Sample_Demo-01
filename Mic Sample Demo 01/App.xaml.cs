using Mic_Sample_Demo_01.Pages;

namespace Mic_Sample_Demo_01;

public partial class App : Application
{
    private readonly SplashIntroPage _splashIntroPage;

    public App(SplashIntroPage splashIntroPage)
    {
        InitializeComponent();
        _splashIntroPage = splashIntroPage;
    }
    
    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(_splashIntroPage);
    } 
}
