using GitHubInterface;

namespace Services;

public static class GitHubSetup
{
    /// <summary>
    /// Registers the GitHub client and the connection service.
    /// The address is fixed to the real GitHub API: it is deliberately not read from configuration.
    /// </summary>
    public static IServiceCollection AddGitHubIntegration(
        this IServiceCollection services,
        Uri? baseAddress = null,
        TimeSpan? timeout = null)
    {
        services
            .AddHttpClient<IGitHubClient, GitHubClient>(client =>
            {
                client.BaseAddress = baseAddress ?? new Uri("https://api.github.com/");
                client.Timeout = timeout ?? TimeSpan.FromSeconds(10);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("deployed-project-monitoring");
                client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
                client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
            })
            // Redirects are followed by hand inside GitHubClient, so the optional token can't be sent elsewhere.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5)
            });

        services.AddScoped<IGitHubConnectionService, GitHubConnectionService>();

        return services;
    }
}