using Mic_Sample_Demo_01.Controls;
using Mic_Sample_Demo_01.Services.Auth;
using Mic_Sample_Demo_01.Services.Auth.Models;
using Mic_Sample_Demo_01.Services.Navigation;
using Mic_Sample_Demo_01.Services.Ui;
using Microsoft.Extensions.DependencyInjection;

namespace Mic_Sample_Demo_01.Pages;

public partial class Login : ContentPage
{
    private readonly IAuthService _authService;
    private readonly INavigationService _navigationService;
    private readonly IServiceProvider _serviceProvider;
    private bool _isSigningIn;
   

    public Login(
    IAuthService authService,
    INavigationService navigationService,
    IServiceProvider serviceProvider)
   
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

        await PerformEmailSignInAsync();
    }

    private async void OnGoogleSignInClicked(object sender, EventArgs e)
    {
        if (_isSigningIn)
            return;

        await PerformProviderSignInAsync(AuthLoginProvider.Google);
    }

    private async void OnTwitterXSignInClicked(object sender, EventArgs e)
    {
        if (_isSigningIn)
            return;

        await PerformProviderSignInAsync(AuthLoginProvider.TwitterX);
    }

    private async Task PerformEmailSignInAsync()
    {
        SetSigningInState(true, "Signing in...");

        try
        {
            var email = EmailEntry.Text?.Trim() ?? string.Empty;
            var password = PasswordEntry.Text ?? string.Empty;

            System.Diagnostics.Debug.WriteLine("[LOGIN] Email sign-in requested.");

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                System.Diagnostics.Debug.WriteLine("[LOGIN] BLOCKED: Email or password is empty.");
                SetSigningInState(false, "Email and password are required.");
                return;
            }

            System.Diagnostics.Debug.WriteLine("[LOGIN] Calling IAuthService.SignInWithEmailAsync.");

            var result = await _authService.SignInWithEmailAsync(email, password);

            await CompleteSignInAsync(result);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[LOGIN] EXCEPTION: {ex}");
            SetSigningInState(false, $"Error: {ex.Message}");
        }
    }

    private async Task PerformProviderSignInAsync(AuthLoginProvider provider)
    {
        SetSigningInState(true, $"Opening {GetProviderDisplayName(provider)} sign-in...");

        try
        {
            System.Diagnostics.Debug.WriteLine($"[LOGIN] Provider sign-in requested: {provider}.");

            var result = await _authService.SignInWithProviderAsync(provider);

            if (result.Succeeded)
            {
                await CompleteSignInAsync(result);
                return;
            }

            System.Diagnostics.Debug.WriteLine($"[LOGIN] Provider sign-in opened: {result.ErrorMessage}");
            SetSigningInState(false, result.ErrorMessage ?? "Complete sign-in in the browser.", EdgeStatusKind.Warning);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[LOGIN] PROVIDER EXCEPTION: {ex}");
            SetSigningInState(false, $"Error: {ex.Message}");
        }
    }

    private async Task CompleteSignInAsync(AuthResult result)
    {
        System.Diagnostics.Debug.WriteLine($"[LOGIN] Auth completed. Succeeded: {result.Succeeded}");

        if (!result.Succeeded)
        {
            SetSigningInState(false, result.ErrorMessage ?? "Sign in failed.");
            return;
        }

        SetStatus("Sign in complete. Opening app...", EdgeStatusKind.Success);

        System.Diagnostics.Debug.WriteLine("[LOGIN] Resolving AppShell from IServiceProvider.");

        var appShell = _serviceProvider.GetRequiredService<AppShell>();

        System.Diagnostics.Debug.WriteLine("[LOGIN] Calling INavigationService.NavigateToAppShell.");

        _navigationService.NavigateToAppShell(appShell);

        System.Diagnostics.Debug.WriteLine("[LOGIN] Navigation request completed.");

        SetSigningInState(false, string.Empty);

        await Task.CompletedTask;
    }

    private void SetSigningInState(
        bool isSigningIn,
        string statusText,
        EdgeStatusKind? statusKind = null)
    {
        _isSigningIn = isSigningIn;

        SetStatus(
            statusText,
            statusKind ?? (isSigningIn ? EdgeStatusKind.Processing : EdgeStatusKind.Error));

        EmailSignInButton.IsEnabled = !isSigningIn;
        GoogleSignInButton.IsEnabled = !isSigningIn;
        TwitterXSignInButton.IsEnabled = !isSigningIn;
    }

    private void SetStatus(string statusText, EdgeStatusKind statusKind)
    {
        LoginStatusChip.Text = statusText;
        LoginStatusChip.StatusKind = string.IsNullOrWhiteSpace(statusText)
            ? EdgeStatusKind.Neutral
            : statusKind;
    }

    private static string GetProviderDisplayName(AuthLoginProvider provider)
    {
        return provider switch
        {
            AuthLoginProvider.Google => "Google",
            AuthLoginProvider.TwitterX => "X / Twitter",
            AuthLoginProvider.Meta => "Meta",
            AuthLoginProvider.Apple => "Apple",
            _ => provider.ToString()
        };
    }
}
