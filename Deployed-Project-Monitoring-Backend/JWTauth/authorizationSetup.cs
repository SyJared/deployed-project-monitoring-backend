using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Security;

public static class AuthorizationSetup
{
	public static IServiceCollection AddAppAuthorization(this IServiceCollection services)
	{
		services.AddAuthorization(options =>
		{
			// Secure by default: every endpoint requires a signed-in user unless it is
			// explicitly marked [AllowAnonymous]. A new endpoint can't be left open by accident.
			options.FallbackPolicy = new AuthorizationPolicyBuilder()
				.RequireAuthenticatedUser()
				.Build();

			options.AddPolicy(AuthPolicies.SameUser, policy => policy
				.RequireAuthenticatedUser()
				.AddRequirements(new SameUserRequirement()));

			options.AddPolicy(AuthPolicies.ProjectOwner, policy => policy
				.RequireAuthenticatedUser()
				.AddRequirements(new ProjectOwnerRequirement()));
		});

		services.AddSingleton<IAuthorizationHandler, SameUserHandler>();
		services.AddScoped<IAuthorizationHandler, ProjectOwnerHandler>();

		return services;
	}
}

public class SameUserRequirement : IAuthorizationRequirement { }

public class ProjectOwnerRequirement : IAuthorizationRequirement { }

internal static class RouteIds
{
	// Reads an integer route value ("projectId", "userId"). Anything else (missing, not a plain number) is "no id".
	public static bool TryGet(AuthorizationHandlerContext context, string name, out int id)
	{
		id = 0;

		return context.Resource is HttpContext http
			&& http.Request.RouteValues.TryGetValue(name, out var raw)
			&& int.TryParse(Convert.ToString(raw, CultureInfo.InvariantCulture),
							NumberStyles.None, CultureInfo.InvariantCulture, out id);
	}
}

// Both handlers only ever call Succeed(). If anything is missing or doesn't match, the requirement
// is simply not met and the request is denied: they fail closed.

public class SameUserHandler : AuthorizationHandler<SameUserRequirement>
{
	protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, SameUserRequirement requirement)
	{
		var userId = context.User.GetUserId();

		if (userId != null && RouteIds.TryGet(context, "userId", out var routeUserId) && routeUserId == userId.Value)
			context.Succeed(requirement);

		return Task.CompletedTask;
	}
}

public class ProjectOwnerHandler : AuthorizationHandler<ProjectOwnerRequirement>
{
	private readonly IProjectAccessService _projectAccess;

	public ProjectOwnerHandler(IProjectAccessService projectAccess)
	{
		_projectAccess = projectAccess;
	}

	protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ProjectOwnerRequirement requirement)
	{
		var userId = context.User.GetUserId();

		if (userId == null || !RouteIds.TryGet(context, "projectId", out var projectId))
			return;

		// Same answer for "doesn't exist" and "not yours", so ids can't be probed.
		if (await _projectAccess.UserOwnsProjectAsync(userId.Value, projectId))
			context.Succeed(requirement);
	}
}