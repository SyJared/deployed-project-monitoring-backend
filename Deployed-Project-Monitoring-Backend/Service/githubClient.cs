using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using GitHubInterface;

namespace Services;

/// <summary>
/// Talks to the GitHub REST API. Only public data is needed, so the optional token (GitHub:Token)
/// should have no permissions at all: it just raises the rate limit.
/// </summary>
public class GitHubClient : IGitHubClient
{
    private const int MaxRedirects = 3;
    private const long MaxResponseBytes = 1_000_000;

    private readonly HttpClient _http;
    private readonly string? _token;
    private readonly ILogger<GitHubClient> _logger;

    public GitHubClient(HttpClient http, IConfiguration configuration, ILogger<GitHubClient> logger)
    {
        _http = http;
        _token = configuration["GitHub:Token"];
        _logger = logger;
    }

    public async Task<GitHubLookupResult> GetRepositoryAsync(string owner, string repo, CancellationToken cancellationToken = default)
    {
        var baseAddress = _http.BaseAddress ?? throw new InvalidOperationException("The GitHub client has no base address.");
        var uri = new Uri(baseAddress, $"repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(repo)}");

        try
        {
            for (var hop = 0; hop <= MaxRedirects; hop++)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, uri);

                // The token goes only to the GitHub API address: every hop is checked below.
                if (!string.IsNullOrWhiteSpace(_token))
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);

                using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

                if (response.StatusCode is HttpStatusCode.MovedPermanently or HttpStatusCode.Found
                    or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect)
                {
                    // Renamed repositories redirect to /repositories/{id}. Follow that, and nothing else.
                    var location = response.Headers.Location;
                    var target = location is null ? null : location.IsAbsoluteUri ? location : new Uri(uri, location);

                    if (target is null || !IsSameOrigin(target, baseAddress)
                        || !target.AbsolutePath.StartsWith("/repositories/", StringComparison.Ordinal))
                    {
                        _logger.LogWarning("GitHub sent a redirect that was not followed.");
                        return new GitHubLookupResult(GitHubLookupStatus.Unavailable);
                    }

                    uri = target;
                    continue;
                }

                return await ReadResultAsync(response, cancellationToken);
            }

            _logger.LogWarning("GitHub redirected too many times.");
            return new GitHubLookupResult(GitHubLookupStatus.Unavailable);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw; // the caller gave up: that is not a GitHub problem
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException)
        {
            _logger.LogWarning("Could not reach GitHub ({ErrorType}).", ex.GetType().Name);
            return new GitHubLookupResult(GitHubLookupStatus.Unavailable);
        }
    }

    private async Task<GitHubLookupResult> ReadResultAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        switch ((int)response.StatusCode)
        {
            case 200:
                return await ReadRepositoryAsync(response, cancellationToken);

            case 404:
                return new GitHubLookupResult(GitHubLookupStatus.NotFound);

            case 403 or 429 when IsRateLimited(response, out var retryAfter):
                return new GitHubLookupResult(GitHubLookupStatus.RateLimited, RetryAfterUtc: retryAfter);

            case 401:
                _logger.LogError("GitHub rejected the configured token. Check GitHub:Token.");
                return new GitHubLookupResult(GitHubLookupStatus.Unavailable);

            default:
                _logger.LogWarning("GitHub answered with status {Status}.", (int)response.StatusCode);
                return new GitHubLookupResult(GitHubLookupStatus.Unavailable);
        }
    }

    private async Task<GitHubLookupResult> ReadRepositoryAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            if (response.Content.Headers.ContentLength > MaxResponseBytes)
                return new GitHubLookupResult(GitHubLookupStatus.Unavailable);

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var limited = new LimitedReadStream(stream, MaxResponseBytes);
            var dto = await JsonSerializer.DeserializeAsync<RepositoryDto>(limited, cancellationToken: cancellationToken);

            if (dto is null || dto.Id <= 0
                || string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.DefaultBranch))
            {
                _logger.LogWarning("GitHub sent a repository response that was missing fields.");
                return new GitHubLookupResult(GitHubLookupStatus.Unavailable);
            }

            return new GitHubLookupResult(GitHubLookupStatus.Found,
                new GitHubRepository(dto.Id, dto.FullName, dto.DefaultBranch, dto.Private));
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or IOException)
        {
            _logger.LogWarning("GitHub sent a repository response that could not be read ({ErrorType}).", ex.GetType().Name);
            return new GitHubLookupResult(GitHubLookupStatus.Unavailable);
        }
    }

    // GitHub signals "slow down" with 403 or 429 plus rate-limit headers. A plain 403 is something else.
    private static bool IsRateLimited(HttpResponseMessage response, out DateTime? retryAfterUtc)
    {
        retryAfterUtc = null;

        if (response.Headers.RetryAfter is { } retryAfter)
        {
            retryAfterUtc = retryAfter.Delta is { } delta
                ? DateTime.UtcNow + delta
                : retryAfter.Date?.UtcDateTime;
            return true;
        }

        if (FirstHeader(response, "x-ratelimit-remaining") == "0")
        {
            if (long.TryParse(FirstHeader(response, "x-ratelimit-reset"), NumberStyles.None, CultureInfo.InvariantCulture, out var reset))
                retryAfterUtc = DateTimeOffset.FromUnixTimeSeconds(reset).UtcDateTime;
            return true;
        }

        return false;
    }

    private static string? FirstHeader(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;

    private static bool IsSameOrigin(Uri a, Uri b) =>
        a.Scheme == b.Scheme
        && a.Host.Equals(b.Host, StringComparison.OrdinalIgnoreCase)
        && a.Port == b.Port;

    private sealed class RepositoryDto
    {
        [JsonPropertyName("id")] public long Id { get; set; }
        [JsonPropertyName("full_name")] public string? FullName { get; set; }
        [JsonPropertyName("private")] public bool Private { get; set; }
        [JsonPropertyName("default_branch")] public string? DefaultBranch { get; set; }
    }

    // Stops reading after a limit, even when the server doesn't announce its size.
    private sealed class LimitedReadStream(Stream inner, long limit) : Stream
    {
        private long _read;

        public override int Read(byte[] buffer, int offset, int count) => Count(inner.Read(buffer, offset, count));

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            Count(await inner.ReadAsync(buffer, cancellationToken));

        private int Count(int n)
        {
            _read += n;
            if (_read > limit) throw new InvalidDataException("The response was too large.");
            return n;
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}