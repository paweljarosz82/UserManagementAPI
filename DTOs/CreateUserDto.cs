namespace UserManagementAPI.DTOs;

public class CreateUserDto
{
    required public string Name { get; set; }
    required public string Email { get; set; }
}