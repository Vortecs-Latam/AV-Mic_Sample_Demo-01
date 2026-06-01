using Mic_Sample_Demo_01.Services.Auth.Models;

namespace Mic_Sample_Demo_01.Services.Auth.Storage;

public interface IAuthTokenStore
{
    Task SaveAsync(AuthSession session, CancellationToken cancellationToken = default);

    Task<AuthSession?> LoadAsync(CancellationToken cancellationToken = default);

    Task ClearAsync(CancellationToken cancellationToken = default);
}
