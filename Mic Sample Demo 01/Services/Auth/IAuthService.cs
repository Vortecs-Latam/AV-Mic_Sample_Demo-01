using Mic_Sample_Demo_01.Services.Auth.Models;

namespace Mic_Sample_Demo_01.Services.Auth;

public interface IAuthService
{
    Task<AuthSession?> GetCurrentSessionAsync(CancellationToken cancellationToken = default);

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

    Task SignOutAsync(CancellationToken cancellationToken = default);

    Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default);

    Task<AuthPermissionSet> GetPermissionsAsync(CancellationToken cancellationToken = default);
}
