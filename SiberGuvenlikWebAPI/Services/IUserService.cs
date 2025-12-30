using SiberGuvenlikWebAPI.Models;

namespace SiberGuvenlikWebAPI.Services;

public interface IUserService
{
    Task<User?> AuthenticateAsync(string username, string password);
    Task<User?> RegisterAsync(string username, string email, string password);
    Task<User?> GetUserByIdAsync(int userId);
    Task<User?> GetUserByUsernameAsync(string username);
}
