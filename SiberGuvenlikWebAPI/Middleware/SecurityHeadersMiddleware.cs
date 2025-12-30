namespace SiberGuvenlikWebAPI.Middleware;

public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<SecurityHeadersMiddleware> _logger;

    public SecurityHeadersMiddleware(RequestDelegate next, ILogger<SecurityHeadersMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // X-Content-Type-Options: MIME sniffing saldýrýlarýný önler
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");

        // X-Frame-Options: Clickjacking saldýrýlarýný önler
        context.Response.Headers.Append("X-Frame-Options", "DENY");

        // X-XSS-Protection: XSS saldýrýlarýna karþý koruma
        context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");

        // Strict-Transport-Security: HTTPS zorunluluðu
        context.Response.Headers.Append("Strict-Transport-Security", "max-age=31536000; includeSubDomains");

        // Content-Security-Policy: Ýçerik güvenlik politikasý
        context.Response.Headers.Append("Content-Security-Policy", 
            "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self'; connect-src 'self'; frame-ancestors 'none'");

        // Referrer-Policy: Referrer bilgisi politikasý
        context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

        // Permissions-Policy: Tarayýcý özellikleri kýsýtlamasý
        context.Response.Headers.Append("Permissions-Policy", 
            "camera=(), microphone=(), geolocation=(), payment=()");

        // Server header'ý kaldýr (sunucu bilgisi gizleme)
        context.Response.Headers.Remove("Server");
        context.Response.Headers.Remove("X-Powered-By");

        await _next(context);
    }
}

public static class SecurityHeadersMiddlewareExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<SecurityHeadersMiddleware>();
    }
}
