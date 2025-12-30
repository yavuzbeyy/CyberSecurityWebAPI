namespace SiberGuvenlikWebAPI.Middleware;

/// <summary>
/// Man-in-the-Middle (MITM) saldýrýlarýna karþý ek koruma katmanlarý
/// HTTPS zorunluluðu, güvenli header'lar ve sertifika kontrolü
/// </summary>
public class AntiMitmMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AntiMitmMiddleware> _logger;
    private readonly IConfiguration _configuration;

    public AntiMitmMiddleware(
        RequestDelegate next, 
        ILogger<AntiMitmMiddleware> logger,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // 1. HTTPS kontrolü - Production'da zorunlu
        if (!context.Request.IsHttps && !IsLocalDevelopment(context))
        {
            _logger.LogWarning("HTTP üzerinden þifresiz baðlantý denemesi: {Path} - {IP}", 
                context.Request.Path, 
                context.Connection.RemoteIpAddress);

            context.Response.StatusCode = 403;
            await context.Response.WriteAsJsonAsync(new 
            { 
                error = "Güvenli baðlantý gerekli",
                message = "Bu API sadece HTTPS üzerinden eriþilebilir"
            });
            return;
        }

        // 2. Þüpheli User-Agent kontrolü
        var userAgent = context.Request.Headers.UserAgent.ToString();
        if (IsSuspiciousUserAgent(userAgent))
        {
            _logger.LogWarning("Þüpheli User-Agent tespit edildi: {UserAgent} - {Path}", 
                userAgent, context.Request.Path);
            
            // Yine de devam et ama logla
        }

        // 3. Host header validation (Host Header Injection korumasý)
        var host = context.Request.Headers.Host.ToString();
        if (!IsValidHost(host))
        {
            _logger.LogWarning("Geçersiz Host header: {Host}", host);
            
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new 
            { 
                error = "Geçersiz istek",
                message = "Host header geçersiz"
            });
            return;
        }

        // 4. Protocol downgrade attack korumasý
        var protocol = context.Request.Protocol;
        if (!protocol.StartsWith("HTTP/2") && !protocol.StartsWith("HTTP/1.1"))
        {
            _logger.LogWarning("Þüpheli protokol: {Protocol}", protocol);
        }

        // 5. X-Forwarded-For header kontrolü (Proxy arkasýnda ise)
        if (context.Request.Headers.ContainsKey("X-Forwarded-For"))
        {
            var forwardedFor = context.Request.Headers["X-Forwarded-For"].ToString();
            _logger.LogInformation("Proxy üzerinden istek: {ForwardedFor}", forwardedFor);
        }

        // Ek güvenlik header'larý ekle
        context.Response.OnStarting(() =>
        {
            // Certificate Transparency
            context.Response.Headers.Append("Expect-CT", "max-age=86400, enforce");
            
            // HTTP Public Key Pinning (dikkatli kullanýlmalý)
            // context.Response.Headers.Add("Public-Key-Pins", "pin-sha256=\"base64==\"; max-age=5184000");

            return Task.CompletedTask;
        });

        await _next(context);
    }

    private static bool IsLocalDevelopment(HttpContext context)
    {
        var host = context.Request.Host.Host;
        return host.Contains("localhost") || host.Contains("127.0.0.1") || host.Contains("::1");
    }

    private static bool IsSuspiciousUserAgent(string userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
            return true;

        // Bilinen bot/scraper pattern'leri
        var suspiciousPatterns = new[] 
        { 
            "sqlmap", "nikto", "nmap", "masscan", "metasploit",
            "burpsuite", "zaproxy", "curl", "wget", "python-requests"
        };

        return suspiciousPatterns.Any(p => 
            userAgent.Contains(p, StringComparison.OrdinalIgnoreCase));
    }

    private bool IsValidHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
            return false;

        // Localhost kontrolü
        if (host.Contains("localhost") || host.Contains("127.0.0.1"))
            return true;

        // Whitelist'ten kontrol et (appsettings'ten alýnabilir)
        var allowedHosts = _configuration.GetSection("Security:AllowedHosts")
            .Get<string[]>() ?? new[] { "localhost", "yourdomain.com" };

        var hostName = host.Split(':')[0]; // Port'u çýkar
        return allowedHosts.Any(ah => 
            hostName.Equals(ah, StringComparison.OrdinalIgnoreCase) || 
            hostName.EndsWith($".{ah}", StringComparison.OrdinalIgnoreCase));
    }
}

public static class AntiMitmMiddlewareExtensions
{
    public static IApplicationBuilder UseAntiMitm(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<AntiMitmMiddleware>();
    }
}
