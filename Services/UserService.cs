using System.ComponentModel.DataAnnotations;
using System.Linq;
using UserManagementAPI.DTOs;
using UserManagementAPI.Models;
using UserManagementAPI.Repositories;

namespace UserManagementAPI.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;

        public UserService(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<User> CreateUserAsync(CreateUserDto createUserDto)
        {
            ValidateDto(createUserDto);

            var user = new User
            {
                Name = createUserDto.Name,
                Email = createUserDto.Email,
                Password = ""
            };

            await _userRepository.AddAsync(user);
            return user;
        }

        public async Task<User?> UpdateUserAsync(UpdateUserDto updateUserDto)
        {
            ValidateDto(updateUserDto);

            var user = await _userRepository.GetByIdAsync(updateUserDto.Id);
            if (user == null) return null;

            user.Name = updateUserDto.Name;
            user.Email = updateUserDto.Email;

            await _userRepository.UpdateAsync(user);
            return user;
        }

        public async Task<User?> GetUserByIdAsync(int userId)
        {
            return await _userRepository.GetByIdAsync(userId);
        }

        public async Task<bool> DeleteUserAsync(int userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null) return false;

            await _userRepository.DeleteAsync(userId);
            return true;
        }

        public async Task<IEnumerable<User>> GetAllUsersAsync()
        {
            return await _userRepository.GetAllAsync();
        }

        private static void ValidateDto(object dto)
        {
            var results = new List<ValidationResult>();
            bool isValid = Validator.TryValidateObject(dto, new ValidationContext(dto), results, true);
            if (!isValid)
            {
                var messages = string.Join("; ", results.Select(r => r.ErrorMessage));
                throw new ValidationException($"Invalid data: {messages}");
            }
        }
    }
}