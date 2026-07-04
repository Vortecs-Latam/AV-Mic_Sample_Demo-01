using Mic_Sample_Demo_01.Services.Navigation;
using Microsoft.Extensions.DependencyInjection;

namespace Mic_Sample_Demo_01.Services.Auth.OAuth;

public sealed class OAuthCallbackService : IOAuthCallbackService
{
    private readonly IAuthService _authService;
    private readonly INavigationService _navigationService;
    private readonly IServiceProvider _serviceProvider;

    public OAuthCallbackService(
        IAuthService authService,
        INavigationService navigationService,
        IServiceProvider serviceProvider)
    {
        _authService = authService;
        _navigationService = navigationService;
        _serviceProvider = serviceProvider;
    }

    public async Task HandleCallbackAsync(Uri callbackUri, CancellationToken cancellationToken = default)
    {
        if (callbackUri is null)
            return;

        System.Diagnostics.Debug.WriteLine($"[OAUTH] Callback received: {callbackUri}");

        var result = await _authService.CompleteProviderSignInAsync(callbackUri, cancellationToken);

        System.Diagnostics.Debug.WriteLine($"[OAUTH] Callback completed. Succeeded: {result.Succeeded}");

        if (!result.Succeeded)
        {
            System.Diagnostics.Debug.WriteLine($"[OAUTH] Callback failed: {result.ErrorMessage}");
            return;
        }

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            var appShell = _serviceProvider.GetRequiredService<AppShell>();
            _navigationService.NavigateToAppShell(appShell);
        });
    }
}
