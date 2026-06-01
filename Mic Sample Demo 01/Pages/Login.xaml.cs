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

    private async void OnSignInClicked(object sender, EventArgs e)
    {
        if (_isSigningIn)
            return;

        _isSigningIn = true;
        StatusLabel.Text = "Signing in...";

        try
        {
            var email = EmailEntry.Text?.Trim() ?? string.Empty;
            var password = PasswordEntry.Text ?? string.Empty;

            var result = await _authService.SignInWithEmailAsync(email, password);

            if (!result.Succeeded)
            {
                StatusLabel.Text = result.ErrorMessage ?? "Sign in failed.";
                return;
            }

            var appShell = _serviceProvider.GetRequiredService<AppShell>();

            await Dispatcher.DispatchAsync(() =>
            {
                if (Application.Current?.Windows.Count > 0)
                    Application.Current.Windows[0].Page = appShell;
            });
        }
        catch (Exception ex)
        {
            StatusLabel.Text = ex.Message;
        }
        finally
        {
            _isSigningIn = false;
        }
    }
}