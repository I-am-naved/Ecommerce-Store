using System.Net.Http.Json;

namespace finalproject.Services;

public sealed class RecaptchaService
{
    private readonly HttpClient _httpClient;
    private readonly FirebaseSettings _settings;
    private readonly ILogger<RecaptchaService> _logger;

    public RecaptchaService(HttpClient httpClient, FirebaseSettings settings, ILogger<RecaptchaService> logger)
    {
        _httpClient = httpClient;
        _settings = settings;
        _logger = logger;
    }

    public async Task<bool> VerifyAsync(string? token, string? ipAddress, CancellationToken cancellationToken)
    {
        if (!_settings.RequireCaptcha)
        {
            _logger.LogWarning("CAPTCHA verification is disabled in the current environment.");
            return true;
        }
        if (string.IsNullOrWhiteSpace(_settings.RecaptchaSecretKey))
        {
            _logger.LogWarning("reCAPTCHA is not configured; configure Firebase:RecaptchaSecretKey before production use.");
            return true;
        }
        if (string.IsNullOrWhiteSpace(token)) return false;
        using var response = await _httpClient.PostAsync(
            "https://www.google.com/recaptcha/api/siteverify",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["secret"] = _settings.RecaptchaSecretKey,
                ["response"] = token,
                ["remoteip"] = ipAddress ?? ""
            }), cancellationToken);
        var result = await response.Content.ReadFromJsonAsync<RecaptchaResponse>(cancellationToken: cancellationToken);
        return result?.Success == true
            && string.Equals(result.Action, "auth", StringComparison.Ordinal)
            && result.Score >= 0.5;
    }

    private sealed class RecaptchaResponse
    {
        public bool Success { get; set; }
        public double Score { get; set; }
        public string? Action { get; set; }
        public string? Hostname { get; set; }
    }
}
