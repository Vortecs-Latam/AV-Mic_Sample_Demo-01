using Mic_Sample_Demo_01.Services.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace Mic_Sample_Demo_01.Pages;

public partial class Login : ContentPage
{
    private readonly IAuthService _authService;
    private readonly IServiceProvider _serviceProvider;
    private bool _isSigningIn;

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

            System.Diagnostics.Debug.WriteLine("PerformSignInAsync: Starting authentication...");

            var result = await _authService.SignInWithEmailAsync(email, password)
                .ConfigureAwait(true);

            System.Diagnostics.Debug.WriteLine($"PerformSignInAsync: Auth result - Succeeded: {result.Succeeded}");

            if (!result.Succeeded)
            {
                StatusLabel.Text = result.ErrorMessage ?? "Sign in failed.";
                _isSigningIn = false;
                return;
            }

            System.Diagnostics.Debug.WriteLine("PerformSignInAsync: Getting AppShell from DI...");
            var appShell = _serviceProvider.GetRequiredService<AppShell>();

            System.Diagnostics.Debug.WriteLine($"PerformSignInAsync: AppShell type: {appShell?.GetType().Name}");
            System.Diagnostics.Debug.WriteLine($"PerformSignInAsync: Current window count: {Application.Current?.Windows.Count}");
            System.Diagnostics.Debug.WriteLine($"PerformSignInAsync: Current page before: {Application.Current?.Windows[0]?.Page?.GetType().Name}");

            System.Diagnostics.Debug.WriteLine("PerformSignInAsync: Setting AppShell as root page...");

            if (Application.Current?.Windows.Count > 0)
            {
                Application.Current.Windows[0].Page = appShell;
                System.Diagnostics.Debug.WriteLine($"PerformSignInAsync: Current page after: {Application.Current?.Windows[0]?.Page?.GetType().Name}");
                System.Diagnostics.Debug.WriteLine("PerformSignInAsync: Navigation complete!");
            }
            else
            {
                StatusLabel.Text = "Navigation error: No window available.";
                _isSigningIn = false;
                System.Diagnostics.Debug.WriteLine("PerformSignInAsync: ERROR - No windows!");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"PerformSignInAsync: Exception - {ex.GetType().Name}: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"PerformSignInAsync: Stack: {ex.StackTrace}");
            StatusLabel.Text = $"Error: {ex.Message}";
            _isSigningIn = false;
        }
    }
}
