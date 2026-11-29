namespace DTOs;

public class GitHubConnectRequest
{
    /// <summary>"owner/name", or a github.com address for the repository.</summary>
    public string? repository { get; set; }
}

public class GitHubConnectionResponse
{
    public bool connected { get; set; }

    /// <summary>"owner/name", spelled the way GitHub spells it.</summary>
    public string? repository { get; set; }

    /// <summary>Always https://github.com/{repository}. Built by the server, never copied from user input.</summary>
    public string? url { get; set; }

    public string? default_branch { get; set; }
    public DateTime? connected_at { get; set; }
}