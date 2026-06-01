using Mic_Sample_Demo_01.Services.Auth.Models;

namespace Mic_Sample_Demo_01.Services.Auth.Providers;

public sealed class SupabaseAuthProvider : IAuthProvider
{
    private readonly SupabaseAuthOptions _options;

    public SupabaseAuthProvider(SupabaseAuthOptions options)
    {
        _options = options;
    }

    public AuthProviderKind ProviderKind => AuthProviderKind.Supabase;

    public Task<AuthResult> SignInWithEmailAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_options.IsConfigured)
            return Task.FromResult(AuthResult.Failure("Supabase Auth is not configured."));

        return Task.FromResult(AuthResult.Failure("Supabase email sign-in package integration is pending."));
    }

    public Task<AuthResult> SignInWithProviderAsync(
        AuthLoginProvider provider,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (provider == AuthLoginProvider.Email)
            return Task.FromResult(AuthResult.Failure("Email provider requires SignInWithEmailAsync."));

        if (!_options.IsConfigured)
            return Task.FromResult(AuthResult.Failure("Supabase Auth is not configured."));

        return Task.FromResult(AuthResult.Failure($"Supabase OAuth sign-in for {provider} is pending."));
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
}
