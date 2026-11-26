namespace Security;

public static class AuthPolicies
{
	/// <summary>The route must contain {projectId}, and that project must belong to the signed-in user.</summary>
	public const string ProjectOwner = "ProjectOwner";

	/// <summary>The route must contain {userId}, and it must be the signed-in user.</summary>
	public const string SameUser = "SameUser";
}