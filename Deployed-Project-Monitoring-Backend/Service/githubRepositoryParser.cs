using System.Text.RegularExpressions;

namespace Services;

/// <summary>
/// Turns what a user typed into a safe owner + repository name, or an error message.
/// Nothing that fails these checks is ever put into a GitHub URL.
/// </summary>
public static class GitHubRepositoryParser
{
    private const int MaxInputLength = 300;

    // GitHub user/organization names: letters, digits and single hyphens, no hyphen at either end, up to 39.
    private static readonly Regex OwnerPattern = new(
        @"^[A-Za-z0-9](?:[A-Za-z0-9]|-(?=[A-Za-z0-9])){0,38}$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    // Repository names: letters, digits, '.', '_' and '-', up to 100.
    private static readonly Regex RepoPattern = new(
        @"^[A-Za-z0-9._-]{1,100}$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static bool TryParse(string? input, out string owner, out string repo, out string error)
    {
        owner = repo = error = string.Empty;

        if (string.IsNullOrWhiteSpace(input))
        {
            error = "Enter a GitHub repository, like owner/name or https://github.com/owner/name.";
            return false;
        }

        var text = input.Trim();

        if (text.Length > MaxInputLength || text.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
        {
            error = "That doesn't look like a GitHub repository address.";
            return false;
        }

        string path;

        if (text.StartsWith("git@github.com:", StringComparison.OrdinalIgnoreCase))
        {
            path = text["git@github.com:".Length..];
        }
        else if (text.Contains("://", StringComparison.Ordinal))
        {
            if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
                || !IsGitHubHost(uri.Host)
                || !string.IsNullOrEmpty(uri.UserInfo)
                || !uri.IsDefaultPort)
            {
                error = "Only github.com repositories are supported.";
                return false;
            }

            path = uri.AbsolutePath; // already without ?query and #fragment
        }
        else
        {
            path = text;

            foreach (var prefix in new[] { "www.github.com/", "github.com/" })
            {
                if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    path = path[prefix.Length..];
                    break;
                }
            }

            var cut = path.IndexOfAny(new[] { '?', '#' });
            if (cut >= 0) path = path[..cut];
        }

        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length < 2)
        {
            error = "Enter both the owner and the repository name, like owner/name.";
            return false;
        }

        var candidateOwner = segments[0];
        var candidateRepo = segments[1];

        if (candidateRepo.Length > 4 && candidateRepo.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            candidateRepo = candidateRepo[..^4];

        if (!OwnerPattern.IsMatch(candidateOwner)
            || !RepoPattern.IsMatch(candidateRepo)
            || candidateRepo is "." or "..")
        {
            error = "That doesn't look like a GitHub repository address.";
            return false;
        }

        owner = candidateOwner;
        repo = candidateRepo;
        return true;
    }

    private static bool IsGitHubHost(string host) =>
        host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
        || host.Equals("www.github.com", StringComparison.OrdinalIgnoreCase);
}