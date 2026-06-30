namespace Mic_Sample_Demo_01.Services.Auth;

public sealed class SupabaseAuthOptions
{
    public string SupabaseUrl { get; init; } = string.Empty;

    public string SupabaseAnonKey { get; init; } = string.Empty;

    public string RedirectUri { get; init; } = "com.companyname.micsampledemo01://auth-callback";

    public Uri AuthTokenEndpoint => new($"{NormalizedSupabaseUrl}/auth/v1/token?grant_type=password");

    public Uri AuthAuthorizeEndpoint => new($"{NormalizedSupabaseUrl}/auth/v1/authorize");

    public Uri AuthLogoutEndpoint => new($"{NormalizedSupabaseUrl}/auth/v1/logout");

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(SupabaseUrl) &&
        !string.IsNullOrWhiteSpace(SupabaseAnonKey) &&
        !SupabaseUrl.Contains("YOUR_SUPABASE_PROJECT", StringComparison.OrdinalIgnoreCase) &&
        !SupabaseAnonKey.Contains("YOUR_SUPABASE_ANON_KEY", StringComparison.OrdinalIgnoreCase);

    private string NormalizedSupabaseUrl => SupabaseUrl.Trim().TrimEnd('/');
}
