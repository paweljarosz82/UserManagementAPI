using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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

app.MapPost("/users", async (IUserService userService, User user) =>
{
    var created = await userService.CreateUserAsync(
        new CreateUserDto { Name = user.Name, Email = user.Email }
    );
    return Results.Created($"/users/{created.Id}", created);
});

app.MapPut("/users/{id:int}", async (IUserService userService, int id, User user) =>
{
    UpdateUserDto updateUserDto = new UpdateUserDto
    {
        Id = id,
        Name = user.Name,
        Email = user.Email,
        Password = user.Password
    };
    User? updated = await userService.UpdateUserAsync(updateUserDto);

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