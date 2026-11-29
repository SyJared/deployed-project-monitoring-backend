namespace GitHubInterface;

public enum GitHubLookupStatus
{
    Found,
    NotFound,      // 404: the repository doesn't exist, or it isn't public
    RateLimited,   // GitHub says we've made too many requests
    Unavailable    // GitHub is down, slow, rejected our token, or sent something we can't use
}

public record GitHubRepository(long Id, string FullName, string DefaultBranch, bool IsPrivate);

public record GitHubLookupResult(
    GitHubLookupStatus Status,
    GitHubRepository? Repository = null,
    DateTime? RetryAfterUtc = null);

public interface IGitHubClient
{
    /// <summary>Looks up a repository. Network and GitHub problems come back as a status, not an exception.</summary>
    Task<GitHubLookupResult> GetRepositoryAsync(string owner, string repo, CancellationToken cancellationToken = default);
}