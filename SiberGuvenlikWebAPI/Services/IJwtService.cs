using System.Security.Claims;

namespace SiberGuvenlikWebAPI.Services;

public interface IJwtService
{
    string GenerateToken(int userId, string username, string email, string role);
    string GenerateRefreshToken();
    ClaimsPrincipal? ValidateToken(string token);
}
