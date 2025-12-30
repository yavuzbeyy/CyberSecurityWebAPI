using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using AspNetCoreRateLimit;
using Scalar.AspNetCore;
using SiberGuvenlikWebAPI.Models;
using SiberGuvenlikWebAPI.Services;
using SiberGuvenlikWebAPI.Middleware;

var builder = WebApplication.CreateBuilder(args);

// JWT Settings Configuration
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>();

// Services
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IUserService, UserService>();

// Controllers
builder.Services.AddControllers();

// JWT Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings?.SecretKey ?? "DefaultSecretKey123!")),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings?.Issuer ?? "SiberGuvenlikWebAPI",
        ValidateAudience = true,
        ValidAudience = jwtSettings?.Audience ?? "SiberGuvenlikWebAPIUsers",
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// CORS - Tum originlere izin ver (Development)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Rate Limiting
builder.Services.AddMemoryCache();
builder.Services.Configure<IpRateLimitOptions>(builder.Configuration.GetSection("IpRateLimiting"));
builder.Services.AddInMemoryRateLimiting();
builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

// OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

// Static Files
app.UseDefaultFiles();
app.UseStaticFiles();

// CORS
app.UseCors("AllowAll");

// Rate Limiting
app.UseIpRateLimiting();

// Auth
app.UseAuthentication();
app.UseAuthorization();

// Scalar API Docs
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Siber Guvenlik API")
               .WithTheme(ScalarTheme.BluePlanet);
    });
}

app.MapControllers();

app.Run();
