using Mic_Sample_Demo_01.Services.Auth.Models;
using Mic_Sample_Demo_01.Services.Auth.Providers;
using Mic_Sample_Demo_01.Services.Auth.Storage;

namespace Mic_Sample_Demo_01.Services.Auth;

public sealed class AuthService : IAuthService
{
    private readonly IAuthProvider _authProvider;
    private readonly IAuthTokenStore _authTokenStore;

    private AuthSession? _currentSession;

    public AuthService(IAuthProvider authProvider, IAuthTokenStore authTokenStore)
    {
        _authProvider = authProvider;
        _authTokenStore = authTokenStore;
    }

    public async Task<AuthSession?> GetCurrentSessionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentSession?.IsUsable(DateTimeOffset.UtcNow) == true)
            return _currentSession;

        var restoredSession = await _authProvider.RestoreSessionAsync(cancellationToken)
            ?? await _authTokenStore.LoadAsync(cancellationToken);

        if (restoredSession?.IsUsable(DateTimeOffset.UtcNow) != true)
        {
            _currentSession = null;
            return null;
        }

        _currentSession = restoredSession;
        return _currentSession;
    }

    public async Task<AuthResult> SignInWithEmailAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var result = await _authProvider.SignInWithEmailAsync(email, password, cancellationToken);
        await StoreSuccessfulSessionAsync(result, cancellationToken);
        return result;
    }

    public async Task<AuthResult> SignInWithProviderAsync(
        AuthLoginProvider provider,
        CancellationToken cancellationToken = default)
    {
        var result = await _authProvider.SignInWithProviderAsync(provider, cancellationToken);
        await StoreSuccessfulSessionAsync(result, cancellationToken);
        return result;
    }

    public async Task<AuthResult> CompleteProviderSignInAsync(
        Uri callbackUri,
        CancellationToken cancellationToken = default)
    {
        var result = await _authProvider.CompleteProviderSignInAsync(callbackUri, cancellationToken);
        await StoreSuccessfulSessionAsync(result, cancellationToken);
        return result;
    }

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        _currentSession = null;
        await _authProvider.SignOutAsync(cancellationToken);
        await _authTokenStore.ClearAsync(cancellationToken);
    }

    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        var session = await GetCurrentSessionAsync(cancellationToken);
        return session?.AccessToken;
    }

    public async Task<AuthPermissionSet> GetPermissionsAsync(CancellationToken cancellationToken = default)
    {
        var session = await GetCurrentSessionAsync(cancellationToken);
        return session?.Permissions ?? AuthPermissionSet.Anonymous;
    }

    private async Task StoreSuccessfulSessionAsync(AuthResult result, CancellationToken cancellationToken)
    {
        if (!result.Succeeded || result.Session is null)
            return;

        _currentSession = result.Session;
        await _authTokenStore.SaveAsync(result.Session, cancellationToken);
    }
}