using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UserManagementAPI.Models;

namespace UserManagementAPI.Repositories
{
    public class InMemoryUserRepository : IUserRepository
    {
        private readonly Dictionary<int, User> _usersById = new();
        private int _nextId = 1;
        private readonly object _lock = new();

        public Task<User> AddAsync(User user)
        {
            lock (_lock)
            {
                user.Id = _nextId++;
                user.CreatedAt = DateTime.UtcNow;
                user.UpdatedAt = user.CreatedAt;
                _usersById[user.Id] = user;
            }

            return Task.FromResult(user);
        }

        public Task<User> UpdateAsync(User user)
        {
            lock (_lock)
            {
                if (!_usersById.TryGetValue(user.Id, out var existing))
                {
                    throw new InvalidOperationException($"User with id {user.Id} not found.");
                }

                user.CreatedAt = existing.CreatedAt;
                user.UpdatedAt = DateTime.UtcNow;
                _usersById[user.Id] = user;
            }

            return Task.FromResult(user);
        }

        public Task<User?> GetByIdAsync(int id)
        {
            User? user;
            lock (_lock)
            {
                _usersById.TryGetValue(id, out user);
            }
            return Task.FromResult(user);
        }

        public Task<IEnumerable<User>> GetAllAsync()
        {
            List<User> snapshot;
            lock (_lock)
            {
                // create a shallow copy to avoid exposing internal state
                snapshot = new List<User>(_usersById.Values);
            }
            return Task.FromResult<IEnumerable<User>>(snapshot);
        }

        public Task DeleteAsync(int id)
        {
            lock (_lock)
            {
                _usersById.Remove(id);
            }
            return Task.CompletedTask;
        }
    }
}