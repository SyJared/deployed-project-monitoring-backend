using DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SDKInterface;
using Security;

namespace Controllers; // <- use the same namespace as your existing controllers

[ApiController]
[Route("api/sdk/heartbeat")]
public class SdkHeartbeatController : ControllerBase
{
    private readonly IHeartbeatService _heartbeatService;

    public SdkHeartbeatController(IHeartbeatService heartbeatService)
    {
        _heartbeatService = heartbeatService;
    }

    // Called by the SDK: authenticated by the project API key (X-API-Key), checked in the service.
    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Post(
        [FromHeader(Name = "X-API-Key")] string? apiKey,
        [FromBody] HeartbeatRequest request)
    {
        var result = await _heartbeatService.ReceiveHeartbeat(apiKey ?? string.Empty, request);

        // The SDK reads `message` from error responses.
        if (result == HeartbeatReceiveResult.Unauthorized)
            return Unauthorized(new { message = "Invalid or missing API key." });

        return Ok(new
        {
            ok = true,
            heartbeat_enabled = result == HeartbeatReceiveResult.Accepted,
            server_time = DateTime.UtcNow
        });
    }

    // Called by the dashboard.
    [Authorize(Policy = AuthPolicies.ProjectOwner)]
    [HttpGet("{projectId:int}")]
    public async Task<IActionResult> Get(int projectId)
    {
        var status = await _heartbeatService.GetHeartbeatStatus(projectId);

        if (status == null)
            return NotFound(new { message = "Project not found." });

        return Ok(status);
    }

    // Called by the dashboard: the on/off switch.
    [Authorize(Policy = AuthPolicies.ProjectOwner)]
    [HttpPut("{projectId:int}/enabled")]
    public async Task<IActionResult> SetEnabled(int projectId, [FromBody] HeartbeatSettingsRequest request)
    {
        var found = await _heartbeatService.SetHeartbeatEnabled(projectId, request.enabled);

        if (!found)
            return NotFound(new { message = "Project not found." });

        return Ok(new { project_id = projectId, heartbeat_enabled = request.enabled });
    }
}