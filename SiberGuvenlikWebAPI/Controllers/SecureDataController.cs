using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SiberGuvenlikWebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SecureDataController : ControllerBase
{
    private readonly ILogger<SecureDataController> _logger;

    public SecureDataController(ILogger<SecureDataController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Tüm yetkili kullanýcýlar eriþebilir
    /// </summary>
    [HttpGet("public-data")]
    public IActionResult GetPublicData()
    {
        var username = User.Identity?.Name ?? "Bilinmeyen";
        _logger.LogInformation("Public data eriþimi: {Username}", username);

        return Ok(new
        {
            message = "Bu veri tüm yetkili kullanýcýlar için eriþilebilir",
            timestamp = DateTime.UtcNow,
            user = username,
            data = new[] { "Data 1", "Data 2", "Data 3" }
        });
    }

    /// <summary>
    /// Sadece User rolüne sahip kullanýcýlar eriþebilir
    /// </summary>
    [HttpGet("user-data")]
    [Authorize(Roles = "User,Admin")]
    public IActionResult GetUserData()
    {
        var username = User.Identity?.Name ?? "Bilinmeyen";
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "Rol yok";
        
        _logger.LogInformation("User data eriþimi: {Username} - {Role}", username, role);

        return Ok(new
        {
            message = "Bu veri User ve Admin rolleri için eriþilebilir",
            timestamp = DateTime.UtcNow,
            user = username,
            role = role,
            data = new
            {
                personalInfo = "Kiþisel bilgiler",
                preferences = "Kullanýcý tercihleri",
                activityLog = new[] { "Giriþ yaptý", "Profil güncellendi", "Veri sorgulandý" }
            }
        });
    }

    /// <summary>
    /// Sadece Admin rolüne sahip kullanýcýlar eriþebilir
    /// </summary>
    [HttpGet("admin-data")]
    [Authorize(Roles = "Admin")]
    public IActionResult GetAdminData()
    {
        var username = User.Identity?.Name ?? "Bilinmeyen";
        _logger.LogInformation("Admin data eriþimi: {Username}", username);

        return Ok(new
        {
            message = "Bu veri sadece Admin rolü için eriþilebilir",
            timestamp = DateTime.UtcNow,
            user = username,
            systemInfo = new
            {
                totalUsers = 150,
                activeUsers = 45,
                serverStatus = "Online",
                lastBackup = DateTime.UtcNow.AddHours(-2)
            },
            sensitiveData = "Hassas sistem bilgileri"
        });
    }

    /// <summary>
    /// Güvenli veri ekleme endpoint'i (POST örneði)
    /// </summary>
    [HttpPost("secure-upload")]
    [Authorize]
    public IActionResult SecureUpload([FromBody] SecureDataRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = "Geçersiz istek", errors = ModelState });

        var username = User.Identity?.Name ?? "Bilinmeyen";
        _logger.LogInformation("Güvenli veri yükleme: {Username} - {Title}", username, request.Title);

        // Burada veri iþleme mantýðý olabilir
        return Ok(new
        {
            message = "Veri güvenli bir þekilde yüklendi",
            timestamp = DateTime.UtcNow,
            uploadedBy = username,
            dataId = Guid.NewGuid()
        });
    }

    /// <summary>
    /// Kritik iþlem - Sadece Admin
    /// </summary>
    [HttpDelete("critical-operation/{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult CriticalOperation(int id)
    {
        var username = User.Identity?.Name ?? "Bilinmeyen";
        _logger.LogWarning("Kritik iþlem gerçekleþtirildi: {Username} - ID: {Id}", username, id);

        return Ok(new
        {
            message = "Kritik iþlem baþarýyla tamamlandý",
            timestamp = DateTime.UtcNow,
            performedBy = username,
            operationId = id
        });
    }
}

public class SecureDataRequest
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
}
