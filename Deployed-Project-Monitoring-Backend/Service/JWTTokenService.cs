using System.Globalization;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Models;

namespace Security;

public class JwtTokenService : IJwtTokenService
{
	private readonly JwtSettings _settings;
	private readonly JsonWebTokenHandler _handler = new();

	public JwtTokenService(JwtSettings settings)
	{
		_settings = settings;
	}

	public JwtTokenResult CreateToken(Users user)
	{
		var now = DateTime.UtcNow;
		var expires = now.AddMinutes(_settings.ExpiresMinutes);

		var descriptor = new SecurityTokenDescriptor
		{
			// Only the user id goes in the token: no name, email or password data.
			Subject = new ClaimsIdentity(new[]
			{
				new Claim(JwtRegisteredClaimNames.Sub, user.id.ToString(CultureInfo.InvariantCulture))
			}),
			Issuer = _settings.Issuer,
			Audience = _settings.Audience,
			IssuedAt = now,
			NotBefore = now,
			Expires = expires,
			SigningCredentials = new SigningCredentials(_settings.CreateSigningKey(), SecurityAlgorithms.HmacSha256)
		};

		return new JwtTokenResult(_handler.CreateToken(descriptor), expires);
	}
}