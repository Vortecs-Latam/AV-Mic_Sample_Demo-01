using Mic_Sample_Demo_01.Services.Auth.Models;
using Mic_Sample_Demo_01.Services.Auth.Storage;

namespace Mic_Sample_Demo_01.Services.Auth.Providers;

public sealed class MockAuthProvider : IAuthProvider
{
    private readonly IAuthTokenStore _authTokenStore;

    public MockAuthProvider(IAuthTokenStore authTokenStore)
    {
        _authTokenStore = authTokenStore;
    }

    public AuthProviderKind ProviderKind => AuthProviderKind.Mock;

    public async Task<AuthResult> SignInWithEmailAsync(
    string email,
    string password,
    CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(email))
            return AuthResult.Failure("Email is required.");

        var session = CreateSession(email, email);

        await _authTokenStore.SaveAsync(session, cancellationToken);

        return AuthResult.Success(session);
    }

    public async Task<AuthResult> SignInWithProviderAsync(
    AuthLoginProvider provider,
    CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (provider == AuthLoginProvider.Email)
            return AuthResult.Failure("Email provider requires SignInWithEmailAsync.");

        var providerName = provider.ToString();
        var session = CreateSession(
            userId: $"mock-{providerName.ToLowerInvariant()}",
            email: null,
            displayName: $"Mock {providerName} User");

        await _authTokenStore.SaveAsync(session, cancellationToken);

        return AuthResult.Success(session);
    }

    public Task<AuthSession?> RestoreSessionAsync(CancellationToken cancellationToken = default)
    {
        return _authTokenStore.LoadAsync(cancellationToken);
    }

    public Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        return _authTokenStore.ClearAsync(cancellationToken);
    }

    private static AuthSession CreateSession(
        string userId,
        string? email,
        string? displayName = null)
    {
        return new AuthSession(
            User: new AuthUser(userId, email, displayName),
            AccessToken: $"mock-token-{Guid.NewGuid():N}",
            RefreshToken: null,
            ExpiresAtUtc: DateTimeOffset.UtcNow.AddHours(8),
            Permissions: AuthPermissionSet.DiagnosticsUser);
    }
}
