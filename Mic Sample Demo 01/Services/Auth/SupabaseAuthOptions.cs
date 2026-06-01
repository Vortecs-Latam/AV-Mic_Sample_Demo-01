namespace Mic_Sample_Demo_01.Services.Auth;

public sealed class SupabaseAuthOptions
{
    public string SupabaseUrl { get; init; } = string.Empty;

    public string SupabaseAnonKey { get; init; } = string.Empty;

    public string RedirectUri { get; init; } = "com.companyname.micsampledemo01://auth-callback";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(SupabaseUrl) &&
        !string.IsNullOrWhiteSpace(SupabaseAnonKey);
}
