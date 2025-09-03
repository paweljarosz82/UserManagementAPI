using System.ComponentModel.DataAnnotations;

namespace UserManagementAPI.DTOs;

public class CreateUserDto
{
    [Required]
    [MinLength(4, ErrorMessage = "Name must be at least 4 characters long.")]
    public required string Name { get; set; }

    [Required]
    [EmailAddress]
    public required string Email { get; set; }
}