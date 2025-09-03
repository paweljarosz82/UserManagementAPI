using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace UserManagementAPI.Middleware
{
    /// <summary>
    /// Middleware that catches unhandled exceptions and returns consistent JSON error responses.
    /// </summary>
    public class ErrorHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ErrorHandlingMiddleware> _logger;
        private readonly IHostEnvironment _environment;

        public ErrorHandlingMiddleware(RequestDelegate next,
            ILogger<ErrorHandlingMiddleware> logger,
            IHostEnvironment environment)
        {
            _next = next;
            _logger = logger;
            _environment = environment;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (ValidationException vex)
            {
                // Known validation error => 400 with consistent JSON shape
                _logger.LogWarning(vex, "Validation error for {Method} {Path}", context.Request.Method, context.Request.Path);
                await WriteJsonErrorAsync(context, HttpStatusCode.BadRequest, "Validation error.", _environment.IsDevelopment() ? vex.Message : null);
            }
            catch (Exception ex)
            {
                // Unexpected error => 500 with consistent JSON shape
                _logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
                var details = _environment.IsDevelopment() ? ex.ToString() : null;
                await WriteJsonErrorAsync(context, HttpStatusCode.InternalServerError, "Internal server error.", details);
            }
        }

        private static async Task WriteJsonErrorAsync(HttpContext context, HttpStatusCode statusCode, string errorMessage, string? details)
        {
            if (context.Response.HasStarted)
            {
                // If the response has already started, we can't write our error payload safely.
                return;
            }

            context.Response.Clear();
            context.Response.StatusCode = (int)statusCode;
            context.Response.ContentType = "application/json";

            object payload;
            if (details is null)
            {
                payload = new { error = errorMessage };
            }
            else
            {
                payload = new { error = errorMessage, details };
            }

            var json = JsonSerializer.Serialize(payload);
            await context.Response.WriteAsync(json);
        }
    }

    public static class ErrorHandlingMiddlewareExtensions
    {
        public static IApplicationBuilder UseErrorHandling(this IApplicationBuilder app)
        {
            return app.UseMiddleware<ErrorHandlingMiddleware>();
        }
    }
}
