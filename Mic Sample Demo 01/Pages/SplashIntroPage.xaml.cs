using System.Threading.Tasks;

namespace Mic_Sample_Demo_01.Pages;

public partial class SplashIntroPage : ContentPage
{
    private readonly AppShell _appShell;
    private bool _hasNavigated;

    public SplashIntroPage(AppShell appShell)
    {
        InitializeComponent();
        _appShell = appShell;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_hasNavigated)
            return;

        _hasNavigated = true;

        try
        {
            await RunIntroAsync();
            SetRootPage(_appShell);
        }
        catch
        {
            SetRootPage(_appShell);
        }
    }

    private static void SetRootPage(Page page)
    {
        if (Application.Current?.Windows.Count > 0)
            Application.Current.Windows[0].Page = page;
        else
            Application.Current!.MainPage = page;
    }

    private async Task RunIntroAsync()
    {
        await Task.WhenAll(
            SplashContent.FadeTo(1, 500, Easing.CubicOut),
            SplashContent.ScaleTo(1.0, 500, Easing.CubicOut)
        );

        await Task.Delay(900);

        await SplashContent.FadeTo(0, 250, Easing.CubicIn);
    }
}
