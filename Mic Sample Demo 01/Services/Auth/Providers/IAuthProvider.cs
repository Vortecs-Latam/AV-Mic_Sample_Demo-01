using Mic_Sample_Demo_01.Services.Auth.Models;

namespace Mic_Sample_Demo_01.Services.Auth.Providers;

public interface IAuthProvider
{
    AuthProviderKind ProviderKind { get; }

    Task<AuthResult> SignInWithEmailAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);

    Task<AuthResult> SignInWithProviderAsync(
        AuthLoginProvider provider,
        CancellationToken cancellationToken = default);

    Task<AuthResult> CompleteProviderSignInAsync(
        Uri callbackUri,
        CancellationToken cancellationToken = default);

    Task<AuthSession?> RestoreSessionAsync(CancellationToken cancellationToken = default);

    Task SignOutAsync(CancellationToken cancellationToken = default);
}
