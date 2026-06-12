using Mic_Sample_Demo_01.Services.Auth;
using Mic_Sample_Demo_01.Services.Navigation;
using System.Threading.Tasks;

namespace Mic_Sample_Demo_01.Pages;

public partial class SplashIntroPage : ContentPage
{
    private readonly AppShell _appShell;
    private readonly Login _login;
    private readonly AuthGateService _authGateService;
    private readonly INavigationService _navigationService;
    private bool _hasNavigated;

    public SplashIntroPage(
        AppShell appShell,
        Login login,
        AuthGateService authGateService,
        INavigationService navigationService)
    {
        InitializeComponent();
        _appShell = appShell;
        _login = login;
        _authGateService = authGateService;
        _navigationService = navigationService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_hasNavigated)
            return;

        _hasNavigated = true;

        try
        {
            System.Diagnostics.Debug.WriteLine("[SPLASH] OnAppearing started.");

            await RunIntroAsync();

            System.Diagnostics.Debug.WriteLine("[SPLASH] Checking usable auth session.");

            var hasUsableSession = await _authGateService.HasUsableSessionAsync();

            System.Diagnostics.Debug.WriteLine($"[SPLASH] Has usable session: {hasUsableSession}");

            if (hasUsableSession)
                _navigationService.NavigateToAppShell(_appShell);
            else
                _navigationService.NavigateToLogin(_login);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SPLASH] EXCEPTION: {ex}");
            _navigationService.NavigateToAppShell(_appShell);
        }
    }

    private async Task RunIntroAsync()
    {
        await Task.WhenAll(
            SplashContent.FadeToAsync(1, 500, Easing.CubicOut),
            SplashContent.ScaleToAsync(1.0, 500, Easing.CubicOut)
        );

        await Task.Delay(900);

        await SplashContent.FadeToAsync(0, 250, Easing.CubicIn);
    }
}