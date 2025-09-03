namespace UserManagementAPI.DTOs;

public class UpdateUserDto
{
    public int Id { get; set; }
    required public string Name { get; set; }
    required public string Email { get; set; }
    required public string Password { get; set; }
}