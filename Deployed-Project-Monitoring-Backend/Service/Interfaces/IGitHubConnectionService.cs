using DTOs;

namespace GitHubInterface;

public enum GitHubConnectOutcome
{
    Connected,
    InvalidInput,
    NotFound,
    PrivateRepository,
    RateLimited,
    Unavailable,
    ProjectNotFound
}

public record GitHubConnectResult(
    GitHubConnectOutcome Outcome,
    GitHubConnectionResponse? Connection = null,
    string? Message = null,
    DateTime? RetryAfterUtc = null);

public interface IGitHubConnectionService
{
    /// <summary>Returns null when the project does not exist.</summary>
    Task<GitHubConnectionResponse?> GetConnectionAsync(int projectId);

    Task<GitHubConnectResult> ConnectAsync(int projectId, string? repositoryInput);

    /// <summary>Returns false when the project does not exist. Disconnecting an unconnected project is fine.</summary>
    Task<bool> DisconnectAsync(int projectId);
}