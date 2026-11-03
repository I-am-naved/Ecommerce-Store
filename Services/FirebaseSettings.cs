namespace finalproject.Services;

public sealed class FirebaseSettings
{
    public string ProjectId { get; set; } = "";
    public string WebApiKey { get; set; } = "";
    public string ServiceAccountPath { get; set; } = "";
    public string RecaptchaSiteKey { get; set; } = "";
    public string RecaptchaSecretKey { get; set; } = "";
    public bool RequireCaptcha { get; set; } = true;
    public int AuthAttemptLimit { get; set; } = 4;
    public int AuthAttemptWindowSeconds { get; set; } = 60;
    public int SuspiciousFailureThreshold { get; set; } = 4;
    public int SuspiciousBlockMinutes { get; set; } = 15;
}
