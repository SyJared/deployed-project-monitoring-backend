using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Security;

public class JwtSettings
{
    /// <summary>Secret used to sign tokens. Never put it in appsettings.json or git.</summary>
    public string Key { get; set; } = string.Empty;

    public string Issuer { get; set; } = "deployed-project-monitoring";
    public string Audience { get; set; } = "deployed-project-monitoring-app";

    /// <summary>How long a login stays valid.</summary>
    public int ExpiresMinutes { get; set; } = 240;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Key) || Encoding.UTF8.GetByteCount(Key) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key is missing or too short. Set a random secret of at least 32 characters: " +
                "dotnet user-secrets set \"Jwt:Key\" \"<random value>\" (in production, use the Jwt__Key environment variable).");
        }

        if (ExpiresMinutes < 1)
            throw new InvalidOperationException("Jwt:ExpiresMinutes must be at least 1.");
    }

    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(Key));

    // One definition of "a valid token", used by the real JwtBearer middleware.
    public TokenValidationParameters CreateValidationParameters() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = CreateSigningKey(),
        RequireSignedTokens = true,
        ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
        ValidateLifetime = true,
        RequireExpirationTime = true,
        ClockSkew = TimeSpan.FromMinutes(1)
    };
}