using DTOs;
using GitHubInterface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Security;
using Services;

namespace Controllers;

[ApiController]
[Route("api/projects/{projectId:int}/github")]
[Authorize]
public class ProjectGitHubController : ControllerBase
{
    private readonly IGitHubConnectionService _gitHubService;

    public ProjectGitHubController(IGitHubConnectionService gitHubService)
    {
        _gitHubService = gitHubService;
    }

    [Authorize(Policy = AuthPolicies.ProjectOwner)]
    [HttpGet]
    public async Task<IActionResult> Get(int projectId)
    {
        var connection = await _gitHubService.GetConnectionAsync(projectId);

        if (connection == null)
            return NotFound(new { message = "Project not found." });

        return Ok(connection);
    }

    [Authorize(Policy = AuthPolicies.ProjectOwner)]
    [HttpPut]
    public async Task<IActionResult> Connect(int projectId, [FromBody] GitHubConnectRequest request)
    {
        var result = await _gitHubService.ConnectAsync(projectId, request.repository);

        switch (result.Outcome)
        {
            case GitHubConnectOutcome.Connected:
                return Ok(result.Connection);

            case GitHubConnectOutcome.InvalidInput:
                return BadRequest(new { message = result.Message });

            case GitHubConnectOutcome.PrivateRepository:
                return BadRequest(new { message = "Only public repositories are supported for now." });

            case GitHubConnectOutcome.NotFound:
                return NotFound(new { message = "We couldn't find a public repository with that name. Check the spelling, and that the repository is public." });

            case GitHubConnectOutcome.RateLimited:
                if (result.RetryAfterUtc is { } retryAt)
                {
                    var seconds = (int)Math.Clamp(Math.Ceiling((retryAt - DateTime.UtcNow).TotalSeconds), 1, 3600);
                    Response.Headers.RetryAfter = seconds.ToString();
                }
                return StatusCode(429, new { message = "GitHub's request limit was reached. Try again in a few minutes." });

            case GitHubConnectOutcome.ProjectNotFound:
                return NotFound(new { message = "Project not found." });

            default:
                return StatusCode(502, new { message = "GitHub isn't responding right now. Try again in a few minutes." });
        }
    }

    [Authorize(Policy = AuthPolicies.ProjectOwner)]
    [HttpDelete]
    public async Task<IActionResult> Disconnect(int projectId)
    {
        var found = await _gitHubService.DisconnectAsync(projectId);

        if (!found)
            return NotFound(new { message = "Project not found." });

        return Ok(new GitHubConnectionResponse { connected = false });
    }
}