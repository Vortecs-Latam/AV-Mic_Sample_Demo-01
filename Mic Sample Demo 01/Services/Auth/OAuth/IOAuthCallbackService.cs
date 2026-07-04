namespace Mic_Sample_Demo_01.Services.Auth.OAuth;

public interface IOAuthCallbackService
{
    Task HandleCallbackAsync(Uri callbackUri, CancellationToken cancellationToken = default);
}
