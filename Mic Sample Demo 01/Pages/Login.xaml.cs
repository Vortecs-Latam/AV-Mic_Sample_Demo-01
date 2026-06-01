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

    private void OnSignInClicked(object sender, EventArgs e)
    {
        if (_isSigningIn)
            return;

        _isSigningIn = true;
        StatusLabel.Text = "Signing in...";

        Task.Run(async () => await PerformSignInAsync());
    }

    private async Task PerformSignInAsync()
    {
        try
        {
            var email = EmailEntry.Text?.Trim() ?? string.Empty;
            var password = PasswordEntry.Text ?? string.Empty;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                StatusLabel.Text = "Email and password are required.";
                _isSigningIn = false;
                return;
            }

            System.Diagnostics.Debug.WriteLine("Login.PerformSignInAsync: Starting authentication");

            var result = await _authService.SignInWithEmailAsync(email, password)
                .ConfigureAwait(false);

            System.Diagnostics.Debug.WriteLine($"Login.PerformSignInAsync: Auth succeeded = {result.Succeeded}");

            if (!result.Succeeded)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    StatusLabel.Text = result.ErrorMessage ?? "Sign in failed.";
                    _isSigningIn = false;
                });
                return;
            }

            System.Diagnostics.Debug.WriteLine("Login.PerformSignInAsync: Getting AppShell");
            var appShell = _serviceProvider.GetRequiredService<AppShell>();

            System.Diagnostics.Debug.WriteLine("Login.PerformSignInAsync: Calling NavigationService");
            _navigationService.NavigateToAppShell(appShell);

            _isSigningIn = false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Login.PerformSignInAsync: Exception - {ex.Message}");
            MainThread.BeginInvokeOnMainThread(() =>
            {
                StatusLabel.Text = $"Error: {ex.Message}";
                _isSigningIn = false;
            });
        }
    }
}
