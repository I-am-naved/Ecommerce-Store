using System.Collections.Concurrent;
using Google.Cloud.Firestore;

namespace finalproject.Services;

public sealed class AuthAbuseProtection
{
    private readonly FirebaseSettings _settings;
    private readonly FirestoreDb? _firestore;
    private readonly ILogger<AuthAbuseProtection> _logger;
    private readonly ConcurrentDictionary<string, AttemptWindow> _attempts = new();
    private readonly ConcurrentDictionary<string, FailureState> _failures = new();
    private readonly ConcurrentDictionary<string, DateTimeOffset> _blockedIps = new();

    public AuthAbuseProtection(FirebaseSettings settings, FirestoreDb? firestore, ILogger<AuthAbuseProtection> logger)
    {
        _settings = settings;
        _firestore = firestore;
        _logger = logger;
    }

    public bool TryBegin(string action, string ipAddress, string? accountKey, out TimeSpan retryAfter)
    {
        retryAfter = TimeSpan.Zero;
        if (_blockedIps.TryGetValue(ipAddress, out var blockedUntil) && blockedUntil > DateTimeOffset.UtcNow)
        {
            retryAfter = blockedUntil - DateTimeOffset.UtcNow;
            return false;
        }

        var normalizedAccount = string.IsNullOrWhiteSpace(accountKey) ? "anonymous" : accountKey.Trim().ToLowerInvariant();
        var key = $"{action}:{ipAddress}:{normalizedAccount}";
        var now = DateTimeOffset.UtcNow;
        var window = _attempts.AddOrUpdate(key,
            _ => new AttemptWindow(now, 1),
            (_, old) => old.StartedAt + TimeSpan.FromSeconds(_settings.AuthAttemptWindowSeconds) <= now
                ? new AttemptWindow(now, 1)
                : old with { Count = old.Count + 1 });

        if (window.Count <= _settings.AuthAttemptLimit) return true;
        retryAfter = window.StartedAt.AddSeconds(_settings.AuthAttemptWindowSeconds) - now;
        return false;
    }

    public async Task RecordFailureAsync(string action, string ipAddress, string? email, CancellationToken cancellationToken)
    {
        var state = _failures.AddOrUpdate(ipAddress,
            _ => new FailureState(1, DateTimeOffset.UtcNow),
            (_, old) => old with { Count = old.Count + 1, LastFailure = DateTimeOffset.UtcNow });
        _logger.LogWarning("Authentication failure for {Action} from {IpAddress}; count {Count}", action, ipAddress, state.Count);

        if (state.Count >= _settings.SuspiciousFailureThreshold)
        {
            var until = DateTimeOffset.UtcNow.AddMinutes(_settings.SuspiciousBlockMinutes);
            _blockedIps[ipAddress] = until;
            _logger.LogWarning("Temporarily blocked suspicious IP {IpAddress} until {BlockedUntil}", ipAddress, until);
        }

        if (_firestore is null) return;
        try
        {
            await _firestore.Collection("securityEvents").AddAsync(new Dictionary<string, object>
            {
                ["type"] = "authentication_failure",
                ["action"] = action,
                ["ipAddress"] = ipAddress,
                ["email"] = email ?? "",
                ["failureCount"] = state.Count,
                ["createdAt"] = Timestamp.GetCurrentTimestamp()
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not write authentication security event to Firestore.");
        }
    }

    public Task RecordSuccessAsync(string action, string ipAddress, string? email, CancellationToken cancellationToken) =>
        WriteEventAsync("authentication_success", action, ipAddress, email, cancellationToken);

    private async Task WriteEventAsync(string type, string action, string ipAddress, string? email, CancellationToken cancellationToken)
    {
        _failures.TryRemove(ipAddress, out _);
        if (_firestore is null) return;
        await _firestore.Collection("securityEvents").AddAsync(new Dictionary<string, object>
        {
            ["type"] = type,
            ["action"] = action,
            ["ipAddress"] = ipAddress,
            ["email"] = email ?? "",
            ["createdAt"] = Timestamp.GetCurrentTimestamp()
        }, cancellationToken);
    }

    private sealed record AttemptWindow(DateTimeOffset StartedAt, int Count);
    private sealed record FailureState(int Count, DateTimeOffset LastFailure);
}
