using Mic_Sample_Demo_01.Services.Auth.Models;

namespace Mic_Sample_Demo_01.Services.Auth.Providers;

public sealed class MockAuthProvider : IAuthProvider
{
    public AuthProviderKind ProviderKind => AuthProviderKind.Mock;

    public Task<AuthResult> SignInWithEmailAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(email))
            return Task.FromResult(AuthResult.Failure("Email is required."));

        var session = CreateSession(email, email);

        return Task.FromResult(AuthResult.Success(session));
    }

    public Task<AuthResult> SignInWithProviderAsync(
        AuthLoginProvider provider,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (provider == AuthLoginProvider.Email)
            return Task.FromResult(AuthResult.Failure("Email provider requires SignInWithEmailAsync."));

        var providerName = provider.ToString();
        var session = CreateSession(
            userId: $"mock-{providerName.ToLowerInvariant()}",
            email: null,
            displayName: $"Mock {providerName} User");

        return Task.FromResult(AuthResult.Success(session));
    }

    public Task<AuthResult> CompleteProviderSignInAsync(
        Uri callbackUri,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(AuthResult.Failure("MockAuthProvider does not use OAuth callbacks."));
    }

    public Task<AuthSession?> RestoreSessionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<AuthSession?>(null);
    }

    public Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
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