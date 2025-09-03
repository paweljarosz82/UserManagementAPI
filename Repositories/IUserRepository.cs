// filepath: /UserManagementAPI/UserManagementAPI/src/UserManagementAPI/Repositories/IUserRepository.cs
using System.Collections.Generic;
using System.Threading.Tasks;
using UserManagementAPI.Models;

namespace UserManagementAPI.Repositories
{
    public interface IUserRepository
    {
        Task<User> AddAsync(User user);
        Task<User> UpdateAsync(User user);
        Task<User?> GetByIdAsync(int id);
        Task<IEnumerable<User>> GetAllAsync();
        Task DeleteAsync(int id);
    }
}