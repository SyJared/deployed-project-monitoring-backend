using Data;
using DTOs;
using GitHubInterface;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Services;

public class GitHubConnectionService : IGitHubConnectionService
{
    private readonly ApplicationDbContext _context;
    private readonly IGitHubClient _gitHub;

    public GitHubConnectionService(ApplicationDbContext context, IGitHubClient gitHub)
    {
        _context = context;
        _gitHub = gitHub;
    }

    public async Task<GitHubConnectionResponse?> GetConnectionAsync(int projectId)
    {
        var project = await _context.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.id == projectId);

        return project == null ? null : ToResponse(project);
    }

    public async Task<GitHubConnectResult> ConnectAsync(int projectId, string? repositoryInput)
    {
        // Check what the user typed first: a bad address never costs a GitHub request.
        if (!GitHubRepositoryParser.TryParse(repositoryInput, out var owner, out var repo, out var error))
            return new GitHubConnectResult(GitHubConnectOutcome.InvalidInput, Message: error);

        var lookup = await _gitHub.GetRepositoryAsync(owner, repo);

        switch (lookup.Status)
        {
            case GitHubLookupStatus.NotFound:
                return new GitHubConnectResult(GitHubConnectOutcome.NotFound);
            case GitHubLookupStatus.RateLimited:
                return new GitHubConnectResult(GitHubConnectOutcome.RateLimited, RetryAfterUtc: lookup.RetryAfterUtc);
            case GitHubLookupStatus.Unavailable:
                return new GitHubConnectResult(GitHubConnectOutcome.Unavailable);
        }

        var found = lookup.Repository!;

        // Only public repositories, even if the server's token happens to be able to see a private one.
        if (found.IsPrivate)
            return new GitHubConnectResult(GitHubConnectOutcome.PrivateRepository);

        // Never store a name we wouldn't have accepted as input.
        if (!GitHubRepositoryParser.TryParse(found.FullName, out _, out _, out _))
            return new GitHubConnectResult(GitHubConnectOutcome.Unavailable);

        var project = await _context.Projects.FirstOrDefaultAsync(p => p.id == projectId);

        if (project == null)
            return new GitHubConnectResult(GitHubConnectOutcome.ProjectNotFound);

        project.github_repo = found.FullName;
        project.github_repo_id = found.Id;
        project.github_default_branch = found.DefaultBranch.Length > 255 ? found.DefaultBranch[..255] : found.DefaultBranch;
        project.github_connected_at = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new GitHubConnectResult(GitHubConnectOutcome.Connected, ToResponse(project));
    }

    public async Task<bool> DisconnectAsync(int projectId)
    {
        var project = await _context.Projects.FirstOrDefaultAsync(p => p.id == projectId);

        if (project == null)
            return false;

        project.github_repo = null;
        project.github_repo_id = null;
        project.github_default_branch = null;
        project.github_connected_at = null;

        await _context.SaveChangesAsync();
        return true;
    }

    private static GitHubConnectionResponse ToResponse(Projects project)
    {
        if (string.IsNullOrEmpty(project.github_repo))
            return new GitHubConnectionResponse { connected = false };

        return new GitHubConnectionResponse
        {
            connected = true,
            repository = project.github_repo,
            url = $"https://github.com/{project.github_repo}",
            default_branch = project.github_default_branch,
            connected_at = project.github_connected_at
        };
    }
}