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
                SetRootPage(_appShell);
            else
                SetRootPage(_login);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SPLASH] EXCEPTION: {ex}");
            SetRootPage(_appShell);
        }
    }

    private static void SetRootPage(Page page)
    {
        System.Diagnostics.Debug.WriteLine($"[SPLASH] Root switch requested. Target: {page.GetType().FullName}");

        var application = Application.Current;

        if (application is null)
        {
            System.Diagnostics.Debug.WriteLine("[SPLASH] BLOCKED: Application.Current is null.");
            return;
        }

        if (application.Windows.Count <= 0)
        {
            System.Diagnostics.Debug.WriteLine("[SPLASH] BLOCKED: No active MAUI window found.");
            return;
        }

        var window = application.Windows[0];

        System.Diagnostics.Debug.WriteLine($"[SPLASH] Current root before: {window.Page?.GetType().FullName ?? "<null>"}");

        window.Page = page;

        System.Diagnostics.Debug.WriteLine($"[SPLASH] Current root after: {window.Page?.GetType().FullName ?? "<null>"}");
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