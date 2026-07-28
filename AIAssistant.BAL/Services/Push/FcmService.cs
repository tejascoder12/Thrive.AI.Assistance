using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AIAssistant.BAL.Services.Push
{
    /// <summary>
    /// Sends notifications via Firebase Cloud Messaging HTTP v1.
    /// Auth: builds + signs a JWT with the service-account RSA key, exchanges it
    /// for a short-lived OAuth2 access token, caches the token until expiry.
    /// </summary>
    public class FcmService : IFcmService
    {
        private const string TokenEndpoint = "https://oauth2.googleapis.com/token";
        private const string FcmScope = "https://www.googleapis.com/auth/firebase.messaging";

        private readonly HttpClient _http;
        private readonly FcmOptions _opts;
        private readonly ILogger<FcmService> _log;
        private readonly ServiceAccount? _account;
        private readonly string _projectId;
        private readonly SemaphoreSlim _tokenLock = new(1, 1);
        private string? _cachedToken;
        private DateTime _tokenExpiresAtUtc;

        public FcmService(HttpClient http, IOptions<FcmOptions> opts, IHostEnvironment env, ILogger<FcmService> log)
        {
            _http = http;
            _opts = opts.Value;
            _log = log;
            _http.Timeout = TimeSpan.FromSeconds(_opts.TimeoutSeconds);

            if (!_opts.Enabled || string.IsNullOrWhiteSpace(_opts.ServiceAccountJsonPath))
            {
                _account = null;
                _projectId = _opts.ProjectId;
                return;
            }

            var resolvedPath = Path.IsPathRooted(_opts.ServiceAccountJsonPath)
                ? _opts.ServiceAccountJsonPath
                : Path.Combine(env.ContentRootPath, _opts.ServiceAccountJsonPath);

            if (!File.Exists(resolvedPath))
            {
                _log.LogWarning("FCM service account file not found at {Path} — push notifications disabled.", resolvedPath);
                _account = null;
                _projectId = _opts.ProjectId;
                return;
            }

            try
            {
                _account = JsonSerializer.Deserialize<ServiceAccount>(File.ReadAllText(resolvedPath))
                    ?? throw new InvalidOperationException("Empty service account JSON.");
                _projectId = string.IsNullOrWhiteSpace(_opts.ProjectId)
                    ? (_account.project_id ?? string.Empty)
                    : _opts.ProjectId;
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Failed to load FCM service account from {Path}", resolvedPath);
                _account = null;
                _projectId = string.Empty;
            }
        }

        public bool IsConfigured => _account != null && !string.IsNullOrWhiteSpace(_projectId);

        public async Task<int> SendToTokensAsync(
            IEnumerable<string> tokens,
            string title,
            string body,
            IDictionary<string, string>? data = null,
            CancellationToken ct = default)
        {
            if (!IsConfigured) return 0;

            var accessToken = await GetAccessTokenAsync(ct);
            var url = $"https://fcm.googleapis.com/v1/projects/{_projectId}/messages:send";
            var success = 0;

            foreach (var token in tokens.Distinct())
            {
                if (string.IsNullOrWhiteSpace(token)) continue;
                // android.notification.{sound,channel_id} are what make the OS play a
                // sound + show a heads-up notification. Without channel_id the phone
                // falls back to a silent default channel on Android 8+. The matching
                // channel ("ai_assistant_reminders") is created on the client via
                // flutter_local_notifications.
                var payload = new
                {
                    message = new
                    {
                        token,
                        notification = new { title, body },
                        data = data ?? new Dictionary<string, string>(),
                        android = new
                        {
                            priority = "high",
                            notification = new
                            {
                                sound = "default",
                                channel_id = "ai_assistant_reminders",
                                default_vibrate_timings = true,
                            }
                        },
                        apns = new
                        {
                            payload = new
                            {
                                aps = new { sound = "default" }
                            }
                        }
                    }
                };
                using var req = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = JsonContent.Create(payload)
                };
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                try
                {
                    using var res = await _http.SendAsync(req, ct);
                    if (res.IsSuccessStatusCode) { success++; continue; }
                    var err = await res.Content.ReadAsStringAsync(ct);
                    _log.LogWarning("FCM send to token returned {Status}: {Err}", res.StatusCode, err);
                }
                catch (Exception ex)
                {
                    _log.LogWarning(ex, "FCM send failed for one token");
                }
            }
            return success;
        }

        private async Task<string> GetAccessTokenAsync(CancellationToken ct)
        {
            if (_cachedToken != null && DateTime.UtcNow < _tokenExpiresAtUtc.AddSeconds(-60))
                return _cachedToken;

            await _tokenLock.WaitAsync(ct);
            try
            {
                if (_cachedToken != null && DateTime.UtcNow < _tokenExpiresAtUtc.AddSeconds(-60))
                    return _cachedToken;

                var jwt = BuildSignedAssertion();
                using var req = new HttpRequestMessage(HttpMethod.Post, TokenEndpoint)
                {
                    Content = new FormUrlEncodedContent(new[]
                    {
                        new KeyValuePair<string, string>("grant_type", "urn:ietf:params:oauth:grant-type:jwt-bearer"),
                        new KeyValuePair<string, string>("assertion", jwt),
                    })
                };
                using var res = await _http.SendAsync(req, ct);
                res.EnsureSuccessStatusCode();
                var token = await res.Content.ReadFromJsonAsync<OAuthTokenResponse>(cancellationToken: ct)
                    ?? throw new InvalidOperationException("Empty token response from Google.");
                _cachedToken = token.access_token;
                _tokenExpiresAtUtc = DateTime.UtcNow.AddSeconds(token.expires_in);
                return _cachedToken!;
            }
            finally
            {
                _tokenLock.Release();
            }
        }

        private string BuildSignedAssertion()
        {
            if (_account is null) throw new InvalidOperationException("No service account loaded.");
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var header = new { alg = "RS256", typ = "JWT" };
            var claims = new
            {
                iss = _account.client_email,
                scope = FcmScope,
                aud = TokenEndpoint,
                exp = now + 3600,
                iat = now,
            };

            string headerB64 = Base64Url(JsonSerializer.SerializeToUtf8Bytes(header));
            string claimsB64 = Base64Url(JsonSerializer.SerializeToUtf8Bytes(claims));
            string signingInput = $"{headerB64}.{claimsB64}";

            using var rsa = LoadRsaFromPem(_account.private_key ?? throw new InvalidOperationException("missing private_key"));
            var signature = rsa.SignData(Encoding.UTF8.GetBytes(signingInput),
                HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            return $"{signingInput}.{Base64Url(signature)}";
        }

        private static RSA LoadRsaFromPem(string pem)
        {
            var rsa = RSA.Create();
            rsa.ImportFromPem(pem.AsSpan());
            return rsa;
        }

        private static string Base64Url(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private class ServiceAccount
        {
            public string? type { get; set; }
            public string? project_id { get; set; }
            public string? private_key_id { get; set; }
            public string? private_key { get; set; }
            public string? client_email { get; set; }
            public string? client_id { get; set; }
            public string? token_uri { get; set; }
        }

        private class OAuthTokenResponse
        {
            public string access_token { get; set; } = string.Empty;
            public int expires_in { get; set; }
            public string token_type { get; set; } = string.Empty;
        }
    }
}
