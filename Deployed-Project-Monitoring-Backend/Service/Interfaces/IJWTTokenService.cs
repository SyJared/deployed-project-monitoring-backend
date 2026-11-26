using Models;

namespace Security;

public record JwtTokenResult(string Token, DateTime ExpiresAtUtc);

public interface IJwtTokenService
{
	JwtTokenResult CreateToken(Users user);
}