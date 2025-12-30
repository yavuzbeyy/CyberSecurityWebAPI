using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SiberGuvenlikWebAPI.Models;
using SiberGuvenlikWebAPI.Services;

namespace SiberGuvenlikWebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IJwtService _jwtService;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IUserService userService, 
        IJwtService jwtService, 
        IOptions<JwtSettings> jwtSettings,
        ILogger<AuthController> logger)
    {
        _userService = userService;
        _jwtService = jwtService;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Kullanýcý giriþi yapar ve JWT token döner
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = "Geçersiz istek", errors = ModelState });

        try
        {
            var user = await _userService.AuthenticateAsync(request.Username, request.Password);

            if (user == null)
            {
                _logger.LogWarning("Baþarýsýz giriþ denemesi: {Username}", request.Username);
                return Unauthorized(new { message = "Kullanýcý adý veya þifre hatalý" });
            }

            var token = _jwtService.GenerateToken(user.Id, user.Username, user.Email, user.Role);
            var refreshToken = _jwtService.GenerateRefreshToken();

            _logger.LogInformation("Baþarýlý giriþ: {Username}", user.Username);

            var response = new LoginResponse
            {
                Token = token,
                RefreshToken = refreshToken,
                ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiryMinutes),
                User = new UserInfo
                {
                    Id = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    Role = user.Role
                }
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login hatasý");
            return StatusCode(500, new { message = "Bir hata oluþtu" });
        }
    }

    /// <summary>
    /// Yeni kullanýcý kaydý oluþturur
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = "Geçersiz istek", errors = ModelState });

        try
        {
            var user = await _userService.RegisterAsync(request.Username, request.Email, request.Password);

            if (user == null)
            {
                _logger.LogWarning("Kayýt baþarýsýz: {Username} - Kullanýcý zaten mevcut", request.Username);
                return BadRequest(new { message = "Kullanýcý adý veya email zaten kullanýmda" });
            }

            _logger.LogInformation("Yeni kullanýcý kaydý: {Username}", user.Username);

            var token = _jwtService.GenerateToken(user.Id, user.Username, user.Email, user.Role);
            var refreshToken = _jwtService.GenerateRefreshToken();

            var response = new LoginResponse
            {
                Token = token,
                RefreshToken = refreshToken,
                ExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiryMinutes),
                User = new UserInfo
                {
                    Id = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    Role = user.Role
                }
            };

            return CreatedAtAction(nameof(GetUserInfo), new { id = user.Id }, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kayýt hatasý");
            return StatusCode(500, new { message = "Bir hata oluþtu" });
        }
    }

    /// <summary>
    /// Giriþ yapmýþ kullanýcýnýn bilgilerini döner
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetUserInfo()
    {
        try
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value 
                ?? User.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                return Unauthorized(new { message = "Geçersiz token" });

            var user = await _userService.GetUserByIdAsync(userId);

            if (user == null)
                return NotFound(new { message = "Kullanýcý bulunamadý" });

            return Ok(new UserInfo
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                Role = user.Role
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kullanýcý bilgisi alma hatasý");
            return StatusCode(500, new { message = "Bir hata oluþtu" });
        }
    }

    /// <summary>
    /// API durumunu kontrol eder
    /// </summary>
    [HttpGet("health")]
    [AllowAnonymous]
    public IActionResult Health()
    {
        return Ok(new 
        { 
            status = "healthy", 
            timestamp = DateTime.UtcNow,
            service = "SiberGuvenlikWebAPI"
        });
    }
}
