using Mic_Sample_Demo_01.Services.Auth;
using System.Threading.Tasks;

namespace Mic_Sample_Demo_01.Pages;

public partial class SplashIntroPage : ContentPage
{
    private readonly AppShell _appShell;
    private readonly Login _login;
    private readonly AuthGateService _authGateService;
    private bool _hasNavigated;

    public SplashIntroPage(
        AppShell appShell,
        Login login,
        AuthGateService authGateService)
    {
        InitializeComponent();
        _appShell = appShell;
        _login = login;
        _authGateService = authGateService;

        // Suscribirse al evento de autenticación exitosa
        Login.AuthenticationSucceeded += OnAuthenticationSucceeded;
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

            var hasUsableSession = await _authGateService.HasUsableSessionAsync();

            if (hasUsableSession)
                SetRootPage(_appShell);
            else
                SetRootPage(_login);
        }
        catch
        {
            SetRootPage(_appShell);
        }
    }

    private void OnAuthenticationSucceeded(object? sender, EventArgs e)
    {
        System.Diagnostics.Debug.WriteLine("SplashIntroPage.OnAuthenticationSucceeded: Navigating to AppShell");
        SetRootPage(_appShell);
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
            SplashContent.FadeToAsync(1, 500, Easing.CubicOut),
            SplashContent.ScaleToAsync(1.0, 500, Easing.CubicOut)
        );

        await Task.Delay(900);

        await SplashContent.FadeToAsync(0, 250, Easing.CubicIn);
    }
}
