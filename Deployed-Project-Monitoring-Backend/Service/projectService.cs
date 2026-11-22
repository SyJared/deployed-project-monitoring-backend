using Data;
using DTOs;
using Microsoft.EntityFrameworkCore;
using Models;
using ProjectInterface;
using Security;
namespace Services;
public class ProjectService : IProjectService
{
	private readonly ApplicationDbContext _context;

	public ProjectService(ApplicationDbContext context)
	{
		_context = context;
	}

    public async Task<ProjectCreationResult?> InsertProject(
    ProjectsInfo projectInfo)
    {
        if (projectInfo == null)
            return null;

        // Generate the original API key.
        var apiKey = ApiKeyGenerator.Generate();

        // Store only its hash.
        var project = new Projects
        {
            project_name = projectInfo.project_name,
            description = projectInfo.description,
            provider = projectInfo.provider,
            deployment_url = projectInfo.deployment_url,
            user_id = projectInfo.user_id,
            api_key_hash = ApiKeyGenerator.Hash(apiKey)
        };

        _context.Projects.Add(project);

        await _context.SaveChangesAsync();

        // Return the original key once, along with the project.
        return new ProjectCreationResult
        {
            Project = project,
            ApiKey = apiKey
        };
    }

    public async Task<List<Projects>> GetProjectsByUserId(int userId)
	{
		return await _context.Projects
			.Where(project => project.user_id == userId)
			.ToListAsync();
	}
}
/*
const { DeploymentMonitor } = require("deployment-monitoring-sdk");

const monitor = new DeploymentMonitor({
    apiKey: process.env.DPM_API_KEY,
});

async function main() {
    try {
        const result = await monitor.reportDeployment({
            version: "1.0.0",
            environment: "Production",
            deployment_id: "sdk-test-001",
            commit_hash: "test-commit",
            deployed_at: new Date().toISOString(),
        });

        console.log("Deployment report successful!");
        console.log(result);
    } catch (error) {
        console.error("Deployment report failed:", error);
    }
}

main();

DPM_API_KEY=dpm_live_N5ot3MLCJ6WnqWOAd2tmh0E1Nql5M2WvjDTq51zDvBk
*/