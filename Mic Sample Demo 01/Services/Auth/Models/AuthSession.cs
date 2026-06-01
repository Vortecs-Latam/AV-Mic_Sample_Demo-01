namespace Mic_Sample_Demo_01.Services.Auth.Models;

public sealed record AuthSession(
    AuthUser User,
    string AccessToken,
    string? RefreshToken,
    DateTimeOffset ExpiresAtUtc,
    AuthPermissionSet Permissions)
{
    public bool IsExpired(DateTimeOffset utcNow)
    {
        return ExpiresAtUtc <= utcNow;
    }

    public bool IsUsable(DateTimeOffset utcNow)
    {
        return !string.IsNullOrWhiteSpace(AccessToken) && !IsExpired(utcNow);
    }
}
