using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace finalproject.Services;

public sealed record FirebaseAuthResult(string LocalId, string Email, string? DisplayName);

public interface IFirebaseAuthenticationService
{
    Task<FirebaseAuthResult> RegisterAsync(string email, string password, string displayName, CancellationToken cancellationToken);
    Task<FirebaseAuthResult> LoginAsync(string email, string password, CancellationToken cancellationToken);
    Task SendPasswordResetAsync(string email, CancellationToken cancellationToken);
}

public sealed class FirebaseAuthenticationService : IFirebaseAuthenticationService
{
    private readonly HttpClient _httpClient;
    private readonly FirebaseSettings _settings;

    public FirebaseAuthenticationService(HttpClient httpClient, FirebaseSettings settings)
    {
        _httpClient = httpClient;
        _settings = settings;
    }

    public Task<FirebaseAuthResult> RegisterAsync(string email, string password, string displayName, CancellationToken cancellationToken) =>
        SendAsync("accounts:signUp", new { email, password, returnSecureToken = true }, cancellationToken, displayName);

    public Task<FirebaseAuthResult> LoginAsync(string email, string password, CancellationToken cancellationToken) =>
        SendAsync("accounts:signInWithPassword", new { email, password, returnSecureToken = true }, cancellationToken, null);

    public async Task SendPasswordResetAsync(string email, CancellationToken cancellationToken)
    {
        EnsureConfigured();
        using var response = await _httpClient.PostAsJsonAsync(
            $"https://identitytoolkit.googleapis.com/v1/accounts:sendOobCode?key={Uri.EscapeDataString(_settings.WebApiKey)}",
            new { requestType = "PASSWORD_RESET", email }, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    private async Task<FirebaseAuthResult> SendAsync(string operation, object payload, CancellationToken cancellationToken, string? displayName)
    {
        EnsureConfigured();
        using var response = await _httpClient.PostAsJsonAsync(
            $"https://identitytoolkit.googleapis.com/v1/{operation}?key={Uri.EscapeDataString(_settings.WebApiKey)}",
            payload, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        var result = await response.Content.ReadFromJsonAsync<FirebaseIdentityResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Firebase returned an empty response.");
        return new FirebaseAuthResult(result.LocalId, result.Email ?? "", displayName);
    }

    private void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(_settings.WebApiKey))
            throw new InvalidOperationException("Firebase WebApiKey is not configured. Add Firebase:WebApiKey to user-secrets or an environment variable.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;
        var error = await response.Content.ReadFromJsonAsync<FirebaseErrorResponse>(cancellationToken: cancellationToken);
        var code = error?.Error?.Message ?? "AUTHENTICATION_FAILED";
        throw new FirebaseAuthenticationException(code);
    }

    private sealed class FirebaseIdentityResponse
    {
        [JsonPropertyName("localId")] public string LocalId { get; set; } = "";
        [JsonPropertyName("email")] public string? Email { get; set; }
    }

    private sealed class FirebaseErrorResponse
    {
        [JsonPropertyName("error")] public FirebaseError? Error { get; set; }
    }

    private sealed class FirebaseError
    {
        [JsonPropertyName("message")] public string? Message { get; set; }
    }
}

public sealed class FirebaseAuthenticationException : Exception
{
    public FirebaseAuthenticationException(string code) : base(code) { }
}
