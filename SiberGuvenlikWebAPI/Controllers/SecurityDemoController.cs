using Microsoft.AspNetCore.Mvc;

namespace SiberGuvenlikWebAPI.Controllers;

/// <summary>
/// Güvenlik test endpoint'leri - Sadece eðitim amaçlý
/// Production'da bu controller kaldýrýlmalý!
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SecurityDemoController : ControllerBase
{
    private readonly ILogger<SecurityDemoController> _logger;

    public SecurityDemoController(ILogger<SecurityDemoController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// XSS saldýrýsýný test etmek için
    /// Deneyin: GET /api/securitydemo/xss-test?input=<script>alert('XSS')</script>
    /// </summary>
    [HttpGet("xss-test")]
    public IActionResult XssTest([FromQuery] string input)
    {
        _logger.LogInformation("XSS test endpoint çaðrýldý: {Input}", input);
        
        return Ok(new 
        { 
            message = "XSS middleware çalýþtý, zararlý içerik engellendi",
            receivedInput = input,
            warning = "Production'da bu endpoint kaldýrýlmalý!"
        });
    }

    /// <summary>
    /// SQL Injection saldýrýsýný test etmek için
    /// Deneyin: GET /api/securitydemo/sql-test?query=' OR '1'='1
    /// </summary>
    [HttpGet("sql-test")]
    public IActionResult SqlTest([FromQuery] string query)
    {
        _logger.LogInformation("SQL injection test endpoint çaðrýldý: {Query}", query);
        
        return Ok(new 
        { 
            message = "SQL Injection middleware çalýþtý, zararlý pattern engellendi",
            receivedQuery = query,
            info = "Gerçek uygulamada EF Core parametrize sorgularý kullanýn",
            warning = "Production'da bu endpoint kaldýrýlmalý!"
        });
    }

    /// <summary>
    /// MITM korumasýný test etmek için
    /// HTTP üzerinden eriþmeyi deneyin
    /// </summary>
    [HttpGet("mitm-test")]
    public IActionResult MitmTest()
    {
        var isHttps = Request.IsHttps;
        var protocol = Request.Protocol;
        var headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString());

        return Ok(new 
        { 
            message = "MITM koruma bilgileri",
            isHttps,
            protocol,
            securityHeaders = headers.Where(h => 
                h.Key.StartsWith("X-") || 
                h.Key.Contains("Security") || 
                h.Key.Contains("Strict")),
            warning = "Production'da sadece HTTPS kullanýn!"
        });
    }

    /// <summary>
    /// Rate limiting test
    /// Bu endpoint'e 30'dan fazla istek gönderin (1 dakika içinde)
    /// </summary>
    [HttpGet("rate-limit-test")]
    public IActionResult RateLimitTest()
    {
        return Ok(new 
        { 
            message = "Rate limiting testi",
            timestamp = DateTime.UtcNow,
            info = "1 dakikada 30 istekten fazla gönderin, 429 hatasý alacaksýnýz",
            currentLimit = "30 req/min genel, 5 req/min login için"
        });
    }

    /// <summary>
    /// CSRF token bilgisi
    /// </summary>
    [HttpGet("csrf-info")]
    public IActionResult CsrfInfo()
    {
        return Ok(new 
        { 
            message = "CSRF koruma bilgisi",
            info = "API'lar genellikle JWT kullandýðý için CSRF token gerektirmez",
            recommendation = "Cookie-based auth kullanýyorsanýz CSRF token ekleyin",
            implementation = "AddAntiforgery() ve ValidateAntiForgeryToken attribute kullanýn"
        });
    }

    /// <summary>
    /// Tüm güvenlik önlemlerinin özeti
    /// </summary>
    [HttpGet("security-summary")]
    public IActionResult SecuritySummary()
    {
        return Ok(new 
        { 
            implementedSecurity = new[]
            {
                "? JWT Authentication (Bearer Token)",
                "? BCrypt Password Hashing",
                "? Rate Limiting (IP-based)",
                "? HTTPS Enforcement",
                "? Security Headers (HSTS, CSP, X-Frame-Options, etc.)",
                "? XSS Protection Middleware",
                "? SQL Injection Protection Middleware",
                "? MITM Protection (HTTPS + Certificate Validation)",
                "? CORS Policy",
                "? Input Validation (Data Annotations)",
                "? Role-based Authorization",
                "? Logging & Monitoring"
            },
            additionalRecommendations = new[]
            {
                "?? API Gateway (Ocelot, YARP)",
                "?? WAF (Web Application Firewall)",
                "?? DDoS Protection (Cloudflare, Azure DDoS)",
                "?? Secrets Management (Azure Key Vault, HashiCorp Vault)",
                "?? API Versioning",
                "?? Health Checks & Monitoring (Prometheus, Grafana)",
                "?? Penetration Testing",
                "?? Security Auditing"
            }
        });
    }
}
