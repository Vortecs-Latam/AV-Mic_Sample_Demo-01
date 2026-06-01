using Mic_Sample_Demo_01.Services.Auth.Models;

namespace Mic_Sample_Demo_01.Services.Auth.Storage;

public sealed class InMemoryAuthTokenStore : IAuthTokenStore
{
    private AuthSession? _session;

    public Task SaveAsync(AuthSession session, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _session = session;

        return Task.CompletedTask;
    }

    public Task<AuthSession?> LoadAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(_session);
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _session = null;

        return Task.CompletedTask;
    }
}