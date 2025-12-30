using System.Text.RegularExpressions;

namespace SiberGuvenlikWebAPI.Middleware;

/// <summary>
/// SQL Injection saldýrýlarýna karþý koruma saðlar
/// Not: EF Core kullanýlýrken parametrize sorgular otomatik koruyor,
/// ancak bu middleware ek bir güvenlik katmaný saðlar
/// </summary>
public class AntiSqlInjectionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AntiSqlInjectionMiddleware> _logger;

    // SQL Injection pattern'leri
    private static readonly Regex[] SqlInjectionPatterns = new[]
    {
        new Regex(@"(\s|^)(union|select|insert|update|delete|drop|create|alter|exec|execute)(\s|$)", 
            RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"(;|\-\-|\/\*|\*\/|xp_|sp_)", 
            RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"('|('')|(--)|(;)|(\s+or\s+))", 
            RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"(\bor\b|\band\b).*?=.*?", 
            RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new Regex(@"(1\s*=\s*1|'1'='1'|1=1)", 
            RegexOptions.IgnoreCase | RegexOptions.Compiled)
    };

    public AntiSqlInjectionMiddleware(RequestDelegate next, ILogger<AntiSqlInjectionMiddleware> logger)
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
            if (ContainsSqlInjection(queryString))
            {
                _logger.LogWarning("SQL Injection denemesi tespit edildi: {Path} - {QueryString}", 
                    context.Request.Path, queryString);
                
                context.Response.StatusCode = 400;
                await context.Response.WriteAsJsonAsync(new 
                { 
                    error = "Güvenlik ihlali tespit edildi",
                    message = "Þüpheli SQL pattern algýlandý"
                });
                return;
            }
        }

        // Request body kontrolü
        if (context.Request.ContentType?.Contains("application/json") == true)
        {
            context.Request.EnableBuffering();
            using var reader = new StreamReader(context.Request.Body, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;

            if (ContainsSqlInjection(body))
            {
                _logger.LogWarning("SQL Injection denemesi (body) tespit edildi: {Path}", 
                    context.Request.Path);
                
                context.Response.StatusCode = 400;
                await context.Response.WriteAsJsonAsync(new 
                { 
                    error = "Güvenlik ihlali tespit edildi",
                    message = "Þüpheli SQL pattern algýlandý"
                });
                return;
            }
        }

        await _next(context);
    }

    private static bool ContainsSqlInjection(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return false;

        // URL decode edilmiþ hali de kontrol et
        var decodedInput = Uri.UnescapeDataString(input);

        foreach (var pattern in SqlInjectionPatterns)
        {
            if (pattern.IsMatch(input) || pattern.IsMatch(decodedInput))
                return true;
        }

        return false;
    }
}

public static class AntiSqlInjectionMiddlewareExtensions
{
    public static IApplicationBuilder UseAntiSqlInjection(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<AntiSqlInjectionMiddleware>();
    }
}
