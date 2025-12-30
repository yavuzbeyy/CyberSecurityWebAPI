using SiberGuvenlikWebAPI.Models;

namespace SiberGuvenlikWebAPI.Services;

public class UserService : IUserService
{
    // In-memory kullanýcý listesi (Gerçek uygulamada veritabaný kullanýlmalýdýr)
    private static readonly List<User> _users = new()
    {
        new User
        {
            Id = 1,
            Username = "admin",
            Email = "admin@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123"),
            Role = "Admin",
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        },
        new User
        {
            Id = 2,
            Username = "user",
            Email = "user@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("User123"),
            Role = "User",
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        }
    };

    public Task<User?> AuthenticateAsync(string username, string password)
    {
        var user = _users.FirstOrDefault(u => 
            u.Username.Equals(username, StringComparison.OrdinalIgnoreCase) && u.IsActive);

        if (user == null)
            return Task.FromResult<User?>(null);

        // BCrypt ile þifre doðrulama
        bool isPasswordValid = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);

        return Task.FromResult(isPasswordValid ? user : null);
    }

    public Task<User?> RegisterAsync(string username, string email, string password)
    {
        // Kullanýcý adý veya email kontrolü
        if (_users.Any(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
            return Task.FromResult<User?>(null);

        if (_users.Any(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
            return Task.FromResult<User?>(null);

        var newUser = new User
        {
            Id = _users.Max(u => u.Id) + 1,
            Username = username,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = "User",
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _users.Add(newUser);
        return Task.FromResult<User?>(newUser);
    }

    public Task<User?> GetUserByIdAsync(int userId)
    {
        var user = _users.FirstOrDefault(u => u.Id == userId && u.IsActive);
        return Task.FromResult(user);
    }

    public Task<User?> GetUserByUsernameAsync(string username)
    {
        var user = _users.FirstOrDefault(u => 
            u.Username.Equals(username, StringComparison.OrdinalIgnoreCase) && u.IsActive);
        return Task.FromResult(user);
    }
}
