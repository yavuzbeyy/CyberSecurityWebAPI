using System.Text.RegularExpressions;

namespace SiberGuvenlikWebAPI.Middleware;

/// <summary>
/// XSS (Cross-Site Scripting) saldýrýlarýna karþý koruma saðlar
/// </summary>
public class AntiXssMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AntiXssMiddleware> _logger;

    // XSS pattern'leri
    private static readonly Regex[] XssPatterns = new[]
    {
        new Regex(@"<script[^>]*>.*?</script>", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"javascript:", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"on\w+\s*=", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"<iframe[^>]*>.*?</iframe>", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"<object[^>]*>.*?</object>", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"<embed[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled)
    };

    public AntiXssMiddleware(RequestDelegate next, ILogger<AntiXssMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Query string kontrolü
        if (context.Request.QueryString.HasValue)
        {
            var queryString = context.Request.QueryString.Value;
            if (ContainsXss(queryString))
            {
                _logger.LogWarning("XSS saldýrý denemesi tespit edildi: {Path} - {QueryString}", 
                    context.Request.Path, queryString);
                
                context.Response.StatusCode = 400;
                await context.Response.WriteAsJsonAsync(new 
                { 
                    error = "Güvenlik ihlali tespit edildi",
                    message = "Zararlý içerik algýlandý"
                });
                return;
            }
        }

        // Request body kontrolü (JSON)
        if (context.Request.ContentType?.Contains("application/json") == true)
        {
            context.Request.EnableBuffering();
            using var reader = new StreamReader(context.Request.Body, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;

            if (ContainsXss(body))
            {
                _logger.LogWarning("XSS saldýrý denemesi (body) tespit edildi: {Path}", 
                    context.Request.Path);
                
                context.Response.StatusCode = 400;
                await context.Response.WriteAsJsonAsync(new 
                { 
                    error = "Güvenlik ihlali tespit edildi",
                    message = "Zararlý içerik algýlandý"
                });
                return;
            }
        }

        await _next(context);
    }

    private static bool ContainsXss(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return false;

        foreach (var pattern in XssPatterns)
        {
            if (pattern.IsMatch(input))
                return true;
        }

        return false;
    }
}

public static class AntiXssMiddlewareExtensions
{
    public static IApplicationBuilder UseAntiXss(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<AntiXssMiddleware>();
    }
}
