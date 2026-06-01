using Mic_Sample_Demo_01.Services.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace Mic_Sample_Demo_01.Pages;

public partial class Login : ContentPage
{
    private readonly IAuthService _authService;
    private readonly IServiceProvider _serviceProvider;
    private bool _isSigningIn;

    public static event EventHandler? AuthenticationSucceeded;

    public Login(IAuthService authService, IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _authService = authService;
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

            var result = await _authService.SignInWithEmailAsync(email, password)
                .ConfigureAwait(false);

            if (!result.Succeeded)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    StatusLabel.Text = result.ErrorMessage ?? "Sign in failed.";
                    _isSigningIn = false;
                });
                return;
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                AuthenticationSucceeded?.Invoke(null, EventArgs.Empty);
                _isSigningIn = false;
            });
        }
        catch (Exception ex)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                StatusLabel.Text = $"Error: {ex.Message}";
                _isSigningIn = false;
            });
        }
    }
}
