using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace UserManagementAPI.Middleware;

public class TokenAuthOptions
{
    // For demo purposes we keep a symmetric key here; in real projects, use configuration/KeyVault.
    public string Issuer { get; set; } = "UserManagementAPI";
    public string Audience { get; set; } = "UserManagementAPI.Client";
    public string SigningKey { get; set; } = "SuperSecretDevelopmentKey_ChangeMe_32+chars"; // must be long enough
    public bool Enabled { get; set; } = true;
}

public class TokenAuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TokenAuthenticationMiddleware> _logger;
    private readonly TokenValidationParameters _validationParameters;
    private readonly TokenAuthOptions _options;

    public TokenAuthenticationMiddleware(RequestDelegate next,
        ILogger<TokenAuthenticationMiddleware> logger,
        IOptions<TokenAuthOptions> options)
    {
        _next = next;
        _logger = logger;
        _options = options.Value;

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        _validationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateIssuer = true,
            ValidIssuer = _options.Issuer,
            ValidateAudience = true,
            ValidAudience = _options.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    }

    public async Task Invoke(HttpContext context)
    {
        if (!_options.Enabled)
        {
            await _next(context);
            return;
        }

        // Allow unauthenticated access to a basic health endpoint and token issuance endpoint
        var path = context.Request.Path.Value ?? string.Empty;
        if (path.Equals("/health", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("/auth/token", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        string? authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            await WriteUnauthorizedAsync(context, reason: "Missing or invalid Authorization header.");
            return;
        }

        var token = authHeader.Substring("Bearer ".Length).Trim();
        var handler = new JwtSecurityTokenHandler();
        try
        {
            var principal = handler.ValidateToken(token, _validationParameters, out var validatedToken);
            if (validatedToken is not JwtSecurityToken jwt || !jwt.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
            {
                await WriteUnauthorizedAsync(context, reason: "Invalid token algorithm.");
                return;
            }

            // Attach principal to HttpContext so downstream can know the user
            context.User = principal;
            await _next(context);
        }
        catch (SecurityTokenException ste)
        {
            _logger.LogWarning(ste, "Token validation failed for {Path}", context.Request.Path);
            await WriteUnauthorizedAsync(context, reason: "Invalid token.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during token validation for {Path}");
            await WriteUnauthorizedAsync(context, reason: "Token validation error.");
        }
    }

    private static async Task WriteUnauthorizedAsync(HttpContext context, string reason)
    {
        if (context.Response.HasStarted)
        {
            return;
        }
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { error = "Unauthorized", details = reason });
    }
}

public static class TokenAuthenticationMiddlewareExtensions
{
    public static IApplicationBuilder UseTokenAuthentication(this IApplicationBuilder app)
    {
        return app.UseMiddleware<TokenAuthenticationMiddleware>();
    }
}