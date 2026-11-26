using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Security;

public static class JwtAuthenticationSetup
{
    public static IServiceCollection AddAppJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();

        // Fail at startup, not on the first login, if the secret is missing or weak.
        settings.Validate();

        services.AddSingleton(settings);
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false; // keep the claim named "sub"
                options.TokenValidationParameters = settings.CreateValidationParameters();
            });

        return services;
    }
}