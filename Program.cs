using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Text.Json;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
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

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

// Global exception handler for unhandled exceptions
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exceptionHandlerFeature = context.Features.Get<IExceptionHandlerFeature>();
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GlobalExceptionHandler");
        var exception = exceptionHandlerFeature?.Error;

        if (exception is ValidationException vex)
        {
            // Treat ValidationException as 400 Bad Request
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            context.Response.ContentType = "application/problem+json";

            var problem = new ProblemDetails
            {
                Title = "Validation error",
                Status = StatusCodes.Status400BadRequest,
                Detail = vex.Message,
                Instance = context.Request.Path
            };

            await context.Response.WriteAsJsonAsync(problem);
            return;
        }

        // Log and return 500 ProblemDetails for other exceptions
        if (exception != null)
        {
            logger.LogError(exception, "Unhandled exception occurred while processing {Method} {Path}", context.Request.Method, context.Request.Path);
        }

        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
        context.Response.ContentType = "application/problem+json";

        var genericProblem = new ProblemDetails
        {
            Title = "An unexpected error occurred",
            Status = StatusCodes.Status500InternalServerError,
            Detail = app.Environment.IsDevelopment() ? exception?.ToString() : "Please contact support if the problem persists.",
            Instance = context.Request.Path
        };

        await context.Response.WriteAsJsonAsync(genericProblem);
    });
});

app.UseHttpsRedirection();

// Request/Response logging middleware - after exception handler, before endpoints
app.UseRequestResponseLogging();

// Ensure authorization middleware is in the pipeline
app.UseAuthorization();

// Map minimal API endpoints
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