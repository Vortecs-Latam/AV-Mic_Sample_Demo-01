using Microsoft.Extensions.DependencyInjection;

namespace Mic_Sample_Demo_01.Services.Auth.Callbacks;

public static class OAuthCallbackDispatcher
{
    public static Task DispatchAsync(Uri? callbackUri)
    {
        if (callbackUri is null)
            return Task.CompletedTask;

        var services = App.Services;
        if (services is null)
        {
            System.Diagnostics.Debug.WriteLine("[OAUTH] BLOCKED: App.Services is null.");
            return Task.CompletedTask;
        }

        try
        {
            var callbackService = services.GetRequiredService<IOAuthCallbackService>();
            return callbackService.HandleCallbackAsync(callbackUri);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[OAUTH] Dispatch exception: {ex}");
            return Task.CompletedTask;
        }
    }
}
