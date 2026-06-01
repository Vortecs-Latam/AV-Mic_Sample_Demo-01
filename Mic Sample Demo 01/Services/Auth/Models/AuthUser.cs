namespace Mic_Sample_Demo_01.Services.Auth.Models;

public sealed record AuthUser(
    string UserId,
    string? Email,
    string? DisplayName);
