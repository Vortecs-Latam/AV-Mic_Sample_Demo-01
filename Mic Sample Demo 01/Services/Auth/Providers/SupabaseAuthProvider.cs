using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mic_Sample_Demo_01.Services.Auth.Models;

namespace Mic_Sample_Demo_01.Services.Auth.Providers;

public sealed class SupabaseAuthProvider : IAuthProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly SupabaseAuthOptions _options;
    private readonly HttpClient _httpClient;

    private AuthSession? _currentSession;

    public SupabaseAuthProvider(SupabaseAuthOptions options, HttpClient httpClient)
    {
        _options = options;
        _httpClient = httpClient;
    }

    public AuthProviderKind ProviderKind => AuthProviderKind.Supabase;

    public async Task<AuthResult> SignInWithEmailAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_options.IsConfigured)
            return AuthResult.Failure("Supabase Auth is not configured. Add your Supabase URL and anon key in MauiProgram.cs.");

        var requestBody = new SupabasePasswordSignInRequest(email, password);

        using var request = new HttpRequestMessage(HttpMethod.Post, _options.AuthTokenEndpoint)
        {
            Content = JsonContent.Create(requestBody, options: JsonOptions)
        };

        AddSupabaseHeaders(request);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
            return AuthResult.Failure(ReadSupabaseError(responseBody, "Supabase email sign-in failed."));

        var signInResponse = JsonSerializer.Deserialize<SupabaseSignInResponse>(responseBody, JsonOptions);

        if (signInResponse is null || string.IsNullOrWhiteSpace(signInResponse.AccessToken))
            return AuthResult.Failure("Supabase sign-in returned an empty session.");

        var session = CreateAuthSession(signInResponse);
        _currentSession = session;

        return AuthResult.Success(session);
    }

    public async Task<AuthResult> SignInWithProviderAsync(
        AuthLoginProvider provider,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (provider == AuthLoginProvider.Email)
            return AuthResult.Failure("Email provider requires SignInWithEmailAsync.");

        if (!_options.IsConfigured)
            return AuthResult.Failure("Supabase Auth is not configured. Add your Supabase URL and anon key in MauiProgram.cs.");

        var providerName = ToSupabaseProviderName(provider);
        if (providerName is null)
            return AuthResult.Failure($"Supabase OAuth provider is not mapped for {provider}.");

        var authorizeUri = BuildProviderAuthorizeUri(providerName);

        await Browser.Default.OpenAsync(authorizeUri, BrowserLaunchMode.SystemPreferred);

        return AuthResult.Failure($"Opened {provider} sign-in in the browser. OAuth callback session exchange is the next implementation step.");
    }

    public Task<AuthSession?> RestoreSessionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_currentSession?.IsUsable(DateTimeOffset.UtcNow) == true ? _currentSession : null);
    }

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_currentSession is not null && _options.IsConfigured)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, _options.AuthLogoutEndpoint);
            AddSupabaseHeaders(request);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

            try
            {
                using var _ = await _httpClient.SendAsync(request, cancellationToken);
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AUTH] Supabase logout request failed: {ex.Message}");
            }
        }

        _currentSession = null;
    }

    private void AddSupabaseHeaders(HttpRequestMessage request)
    {
        request.Headers.TryAddWithoutValidation("apikey", _options.SupabaseAnonKey);
    }

    private Uri BuildProviderAuthorizeUri(string providerName)
    {
        var query = new Dictionary<string, string?>
        {
            ["provider"] = providerName,
            ["redirect_to"] = _options.RedirectUri
        };

        var queryString = string.Join(
            "&",
            query.Select(item => $"{Uri.EscapeDataString(item.Key)}={Uri.EscapeDataString(item.Value ?? string.Empty)}"));

        return new Uri($"{_options.AuthAuthorizeEndpoint}?{queryString}");
    }

    private static string? ToSupabaseProviderName(AuthLoginProvider provider)
    {
        return provider switch
        {
            AuthLoginProvider.Google => "google",
            AuthLoginProvider.TwitterX => "twitter",
            AuthLoginProvider.Meta => "facebook",
            AuthLoginProvider.Apple => "apple",
            _ => null
        };
    }

    private static AuthSession CreateAuthSession(SupabaseSignInResponse response)
    {
        var expiresAtUtc = response.ExpiresAt.HasValue
            ? DateTimeOffset.FromUnixTimeSeconds(response.ExpiresAt.Value)
            : DateTimeOffset.UtcNow.AddSeconds(response.ExpiresIn ?? 3600);

        var userId = response.User?.Id ?? string.Empty;
        var email = response.User?.Email;
        var displayName = response.User?.UserMetadata?.FullName
            ?? response.User?.UserMetadata?.Name
            ?? email;

        var user = new AuthUser(userId, email, displayName);

        return new AuthSession(
            user,
            response.AccessToken ?? string.Empty,
            response.RefreshToken,
            expiresAtUtc,
            AuthPermissionSet.StandardUser);
    }

    private static string ReadSupabaseError(string responseBody, string fallbackMessage)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
            return fallbackMessage;

        try
        {
            var error = JsonSerializer.Deserialize<SupabaseErrorResponse>(responseBody, JsonOptions);
            return error?.Message
                ?? error?.Msg
                ?? error?.ErrorDescription
                ?? error?.Error
                ?? fallbackMessage;
        }
        catch (JsonException)
        {
            return fallbackMessage;
        }
    }

    private sealed record SupabasePasswordSignInRequest(
        [property: JsonPropertyName("email")] string Email,
        [property: JsonPropertyName("password")] string Password);

    private sealed record SupabaseSignInResponse(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("refresh_token")] string? RefreshToken,
        [property: JsonPropertyName("expires_in")] int? ExpiresIn,
        [property: JsonPropertyName("expires_at")] long? ExpiresAt,
        [property: JsonPropertyName("user")] SupabaseUserResponse? User);

    private sealed record SupabaseUserResponse(
        [property: JsonPropertyName("id")] string? Id,
        [property: JsonPropertyName("email")] string? Email,
        [property: JsonPropertyName("user_metadata")] SupabaseUserMetadataResponse? UserMetadata);

    private sealed record SupabaseUserMetadataResponse(
        [property: JsonPropertyName("full_name")] string? FullName,
        [property: JsonPropertyName("name")] string? Name);

    private sealed record SupabaseErrorResponse(
        [property: JsonPropertyName("error")] string? Error,
        [property: JsonPropertyName("error_description")] string? ErrorDescription,
        [property: JsonPropertyName("msg")] string? Msg,
        [property: JsonPropertyName("message")] string? Message);
}
