using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using UserManagementAPI.DTOs;
using UserManagementAPI.Models;
using UserManagementAPI.Repositories;
using UserManagementAPI.Services;
using UserManagementAPI.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Configure request/response logging options (can be overridden via appsettings)
builder.Services.Configure<RequestResponseLoggingOptions>(options =>
{
    options.LogRequestBody = builder.Environment.IsDevelopment();
    options.LogResponseBody = builder.Environment.IsDevelopment();
    options.MaxBodyLengthToLog = 4096; // 4KB
});
builder.Services.AddSingleton<IUserService, UserService>();
builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();

// Configure token auth options (can be overridden in appsettings)
builder.Services.Configure<TokenAuthOptions>(builder.Configuration.GetSection("TokenAuth"));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

// Global error handling middleware that returns consistent JSON error shape
app.UseErrorHandling();

app.UseHttpsRedirection();

// Token authentication middleware - validates bearer tokens (after error handling)
app.UseTokenAuthentication();

// Request/Response logging middleware - place logging last among custom middleware
app.UseRequestResponseLogging();

// Ensure authorization middleware is in the pipeline
app.UseAuthorization();

// Map minimal API endpoints

// Public endpoint to obtain a JWT token for testing/demo
app.MapPost("/auth/token", (IOptions<TokenAuthOptions> options, [FromBody] Dictionary<string, string>? body) =>
{
    // Minimal validation; in real apps validate credentials from a user store
    var username = (body != null && body.TryGetValue("username", out var u) && !string.IsNullOrWhiteSpace(u)) ? u.Trim() : "demo-user";

    var opts = options.Value;
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opts.SigningKey));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var claims = new[]
    {
        new Claim(ClaimTypes.Name, username),
        new Claim(ClaimTypes.NameIdentifier, "1")
    };

    var jwtToken = new JwtSecurityToken(
        issuer: opts.Issuer,
        audience: opts.Audience,
        claims: claims,
        notBefore: DateTime.UtcNow,
        expires: DateTime.UtcNow.AddHours(1),
        signingCredentials: creds
    );

    var tokenString = new JwtSecurityTokenHandler().WriteToken(jwtToken);
    return Results.Ok(new { token = tokenString, expires = jwtToken.ValidTo });
});

app.MapGet("/users", async (IUserService userService) =>
{
    try
    {
        var users = await userService.GetAllUsersAsync();
        return Results.Ok(users);
    }
    catch (ValidationException vex)
    {
        return Results.Problem(title: "Validation error", detail: vex.Message, statusCode: StatusCodes.Status400BadRequest);
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "An unexpected error occurred", detail: app.Environment.IsDevelopment() ? ex.ToString() : null, statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.MapGet("/users/{id:int}", async (IUserService userService, int id) =>
{
    try
    {
        var user = await userService.GetUserByIdAsync(id);
        return user is null ? Results.NotFound() : Results.Ok(user);
    }
    catch (ValidationException vex)
    {
        return Results.Problem(title: "Validation error", detail: vex.Message, statusCode: StatusCodes.Status400BadRequest);
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "An unexpected error occurred", detail: app.Environment.IsDevelopment() ? ex.ToString() : null, statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.MapPost("/users", async (IUserService userService, CreateUserDto dto) =>
{
    try
    {
        // Validate DTO using DataAnnotations
        var validationResults = new List<ValidationResult>();
        bool isValid = Validator.TryValidateObject(dto, new ValidationContext(dto), validationResults, true);
        if (!isValid)
        {
            var errors = validationResults
                .GroupBy(v => v.MemberNames.FirstOrDefault() ?? "")
                .ToDictionary(g => g.Key, g => g.Select(v => v.ErrorMessage ?? "Invalid").ToArray());
            return Results.ValidationProblem(errors);
        }

        var created = await userService.CreateUserAsync(dto);
        return Results.Created($"/users/{created.Id}", created);
    }
    catch (ValidationException vex)
    {
        return Results.Problem(title: "Validation error", detail: vex.Message, statusCode: StatusCodes.Status400BadRequest);
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "An unexpected error occurred", detail: app.Environment.IsDevelopment() ? ex.ToString() : null, statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.MapPut("/users/{id:int}", async (IUserService userService, int id, UpdateUserDto dto) =>
{
    try
    {
        dto.Id = id;

        var validationResults = new List<ValidationResult>();
        bool isValid = Validator.TryValidateObject(dto, new ValidationContext(dto), validationResults, true);
        if (!isValid)
        {
            var errors = validationResults
                .GroupBy(v => v.MemberNames.FirstOrDefault() ?? "")
                .ToDictionary(g => g.Key, g => g.Select(v => v.ErrorMessage ?? "Invalid").ToArray());
            return Results.ValidationProblem(errors);
        }

        User? updated = await userService.UpdateUserAsync(dto);
        return updated != null ? Results.NoContent() : Results.NotFound();
    }
    catch (ValidationException vex)
    {
        return Results.Problem(title: "Validation error", detail: vex.Message, statusCode: StatusCodes.Status400BadRequest);
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "An unexpected error occurred", detail: app.Environment.IsDevelopment() ? ex.ToString() : null, statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.MapDelete("/users/{id:int}", async (IUserService userService, int id) =>
{
    try
    {
        var deleted = await userService.DeleteUserAsync(id);
        return deleted ? Results.NoContent() : Results.NotFound();
    }
    catch (ValidationException vex)
    {
        return Results.Problem(title: "Validation error", detail: vex.Message, statusCode: StatusCodes.Status400BadRequest);
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "An unexpected error occurred", detail: app.Environment.IsDevelopment() ? ex.ToString() : null, statusCode: StatusCodes.Status500InternalServerError);
    }
});

// Also map controllers in case you have controller-based routes
app.MapControllers();

app.Run();