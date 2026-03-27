using Microsoft.Maui;
using Mic_Sample_Demo_01.Pages;

namespace Mic_Sample_Demo_01;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }
    
    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new SplashIntroPage());
    } 
}