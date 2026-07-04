namespace Mic_Sample_Demo_01.Services.Auth.Callbacks;

public interface IOAuthCallbackService
{
    Task HandleCallbackAsync(Uri callbackUri, CancellationToken cancellationToken = default);
}
