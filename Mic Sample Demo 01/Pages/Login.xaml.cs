using Mic_Sample_Demo_01.Services.Auth;
using Mic_Sample_Demo_01.Services.Navigation;
using Microsoft.Extensions.DependencyInjection;

namespace Mic_Sample_Demo_01.Pages;

public partial class Login : ContentPage
{
    private readonly IAuthService _authService;
    private readonly INavigationService _navigationService;
    private readonly IServiceProvider _serviceProvider;
    private bool _isSigningIn;

    public Login(IAuthService authService, INavigationService navigationService, IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _authService = authService;
        _navigationService = navigationService;
        _serviceProvider = serviceProvider;
    }

    private async void OnSignInClicked(object sender, EventArgs e)
    {
        if (_isSigningIn)
            return;

        _isSigningIn = true;
        StatusLabel.Text = "Signing in...";

        await PerformSignInAsync();
    }

    private async Task PerformSignInAsync()
    {
        try
        {
            var email = EmailEntry.Text?.Trim() ?? string.Empty;
            var password = PasswordEntry.Text ?? string.Empty;

            System.Diagnostics.Debug.WriteLine("[LOGIN] Sign-in requested.");

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                System.Diagnostics.Debug.WriteLine("[LOGIN] BLOCKED: Email or password is empty.");
                StatusLabel.Text = "Email and password are required.";
                _isSigningIn = false;
                return;
            }

            System.Diagnostics.Debug.WriteLine("[LOGIN] Calling IAuthService.SignInWithEmailAsync.");

            var result = await _authService.SignInWithEmailAsync(email, password);

            System.Diagnostics.Debug.WriteLine($"[LOGIN] Auth completed. Succeeded: {result.Succeeded}");

            if (!result.Succeeded)
            {
                StatusLabel.Text = result.ErrorMessage ?? "Sign in failed.";
                _isSigningIn = false;
                return;
            }

            StatusLabel.Text = "Sign in complete. Opening app...";

            System.Diagnostics.Debug.WriteLine("[LOGIN] Resolving AppShell from IServiceProvider.");

            var appShell = _serviceProvider.GetRequiredService<AppShell>();

            System.Diagnostics.Debug.WriteLine("[LOGIN] Calling INavigationService.NavigateToAppShell.");

            _navigationService.NavigateToAppShell(appShell);

            System.Diagnostics.Debug.WriteLine("[LOGIN] Navigation request completed.");

            _isSigningIn = false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[LOGIN] EXCEPTION: {ex}");
            StatusLabel.Text = $"Error: {ex.Message}";
            _isSigningIn = false;
        }
    }
}