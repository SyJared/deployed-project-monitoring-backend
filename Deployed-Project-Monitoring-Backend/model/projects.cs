using System.ComponentModel.DataAnnotations;
using Enums;
namespace Models;

public class Projects
{
    public int id { get; set; }
    public int user_id { get; set; }
    public string project_name { get; set; } = string.Empty;
    public string provider { get; set; } = string.Empty;
    public string deployment_url { get; set; } = string.Empty;
    public string description { get; set; } = string.Empty;
    public DateTime created_at { get; set; } = DateTime.UtcNow;
    public DateTime last_checked_at { get; set; }
    public DeploymentStatus status { get; set; } = DeploymentStatus.Unknown;

    public Users? User { get; set; }
    public ICollection<DeploymentChecks> DeploymentChecks { get; set; }
    = new List<DeploymentChecks>();

    public string? api_key_hash { get; set; }

    public bool heartbeat_enabled { get; set; }

    // The project's public GitHub repository, if one is connected.
    [MaxLength(140)]
    public string? github_repo { get; set; }          // "owner/name", as GitHub spells it
    public long? github_repo_id { get; set; }         // GitHub's permanent id: survives renames
    [MaxLength(255)]
    public string? github_default_branch { get; set; }
    public DateTime? github_connected_at { get; set; }
}