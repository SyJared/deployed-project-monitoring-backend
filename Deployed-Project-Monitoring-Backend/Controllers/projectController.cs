using DTOs;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectInterface;
using Security;

namespace Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly IProjectService _projectService;
    public ProjectsController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    [HttpPost("insert")]
    public async Task<IActionResult> InsertProject(
        [FromBody] ProjectsInfo projectInfo)
    {
        // The owner is the signed-in user from the token, never an id sent by the client.
        var userId = User.GetUserId();

        if (userId == null)
            return Unauthorized();

        projectInfo.user_id = userId.Value;

        var result = await _projectService.InsertProject(projectInfo);

        if (result == null)
        {
            return BadRequest(new
            {
                message = "Failed to insert project."
            });
        }

        var project = result.Project;

        return StatusCode(201, new
        {
            message = "Project inserted successfully.",
            project = new
            {
                project.id,
                project.project_name,
                project.description,
                project.deployment_url,
                project.provider,
                project.user_id
            },
            api_key = result.ApiKey
        });
    }


    [Authorize(Policy = AuthPolicies.SameUser)]
    [HttpGet("user/{userId:int}")]
    public async Task<IActionResult> GetProjectsByUserId([FromRoute] int userId)
    {
        var projects = await _projectService.GetProjectsByUserId(userId);
        return Ok(projects.Select(project => new
        {
            project.id,
            project.project_name,
            project.description,
            project.deployment_url,
            project.provider,
            project.user_id,
            project.created_at,
            project.last_checked_at,
            project.status
        }));
    }
}