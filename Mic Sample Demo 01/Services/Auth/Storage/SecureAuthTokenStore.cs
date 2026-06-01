using System.Text.Json;
using Mic_Sample_Demo_01.Services.Auth.Models;
using Microsoft.Maui.Storage;

namespace Mic_Sample_Demo_01.Services.Auth.Storage;

public sealed class SecureAuthTokenStore : IAuthTokenStore
{
    private const string SessionKey = "avecion.auth.session.v1";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task SaveAsync(AuthSession session, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var json = JsonSerializer.Serialize(session, JsonOptions);
        await SecureStorage.Default.SetAsync(SessionKey, json);
    }

    public async Task<AuthSession?> LoadAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var json = await SecureStorage.Default.GetAsync(SessionKey);

            if (string.IsNullOrWhiteSpace(json))
                return null;

            return JsonSerializer.Deserialize<AuthSession>(json, JsonOptions);
        }
        catch
        {
            await ClearAsync(cancellationToken);
            return null;
        }
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        SecureStorage.Default.Remove(SessionKey);
        return Task.CompletedTask;
    }
}
