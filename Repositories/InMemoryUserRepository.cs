using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UserManagementAPI.Models;

namespace UserManagementAPI.Repositories
{
    public class InMemoryUserRepository : IUserRepository
    {
        private readonly List<User> _users = new();
        private int _nextId = 1;
        private readonly object _lock = new();

        public Task<User> AddAsync(User user)
        {
            lock (_lock)
            {
                user.Id = _nextId++;
                user.CreatedAt = DateTime.UtcNow;
                user.UpdatedAt = user.CreatedAt;
                _users.Add(user);
            }

            return Task.FromResult(user);
        }

        public Task<User> UpdateAsync(User user)
        {
            lock (_lock)
            {
                var index = _users.FindIndex(u => u.Id == user.Id);
                if (index == -1)
                {
                    throw new InvalidOperationException($"User with id {user.Id} not found.");
                }

                user.UpdatedAt = DateTime.UtcNow;
                _users[index] = user;
            }

            return Task.FromResult(user);
        }

        public Task<User?> GetByIdAsync(int id)
        {
            User? user;
            lock (_lock)
            {
                user = _users.FirstOrDefault(u => u.Id == id);
            }
            return Task.FromResult(user);
        }

        public Task<IEnumerable<User>> GetAllAsync()
        {
            IEnumerable<User> snapshot;
            lock (_lock)
            {
                snapshot = _users.Select(u => u).ToList();
            }
            return Task.FromResult(snapshot);
        }

        public Task DeleteAsync(int id)
        {
            lock (_lock)
            {
                var user = _users.FirstOrDefault(u => u.Id == id);
                if (user != null)
                {
                    _users.Remove(user);
                }
            }
            return Task.CompletedTask;
        }
    }
}