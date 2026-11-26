namespace Security;

public interface IProjectAccessService
{
	/// <summary>True only if the project exists and belongs to the user.</summary>
	Task<bool> UserOwnsProjectAsync(int userId, int projectId);
}