using Mic_Sample_Demo_01.Services.Auth.Models;

namespace Mic_Sample_Demo_01.Services.Auth;

public sealed class AuthGateService
{
    private readonly IAuthService _authService;

    public AuthGateService(IAuthService authService)
    {
        _authService = authService;
    }

    public async Task<bool> HasUsableSessionAsync(CancellationToken cancellationToken = default)
    {
        var session = await _authService.GetCurrentSessionAsync(cancellationToken);
        return session?.IsUsable(DateTimeOffset.UtcNow) == true;
    }

    public Task<AuthPermissionSet> GetPermissionsAsync(CancellationToken cancellationToken = default)
    {
        return _authService.GetPermissionsAsync(cancellationToken);
    }
}
