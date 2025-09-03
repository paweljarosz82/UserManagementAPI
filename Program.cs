using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using UserManagementAPI.DTOs;
using UserManagementAPI.Models;
using UserManagementAPI.Repositories;
using UserManagementAPI.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddSingleton<IUserService, UserService>();
builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();

// Ensure authorization middleware is in the pipeline
app.UseAuthorization();

// Map minimal API endpoints
app.MapGet("/users", async (IUserService userService) =>
{
    var users = await userService.GetAllUsersAsync();
    return Results.Ok(users);
});

app.MapGet("/users/{id:int}", async (IUserService userService, int id) =>
{
    var user = await userService.GetUserByIdAsync(id);
    return user is null ? Results.NotFound() : Results.Ok(user);
});

app.MapPost("/users", async (IUserService userService, CreateUserDto dto) =>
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
});

app.MapPut("/users/{id:int}", async (IUserService userService, int id, UpdateUserDto dto) =>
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
});

app.MapDelete("/users/{id:int}", async (IUserService userService, int id) =>
{
    var deleted = await userService.DeleteUserAsync(id);
    return deleted ? Results.NoContent() : Results.NotFound();
});

// Also map controllers in case you have controller-based routes
app.MapControllers();

app.Run();