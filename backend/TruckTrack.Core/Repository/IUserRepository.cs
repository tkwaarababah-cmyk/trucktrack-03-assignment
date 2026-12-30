
using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Repository
{
    public interface IUserRepository
    {
        Task<User?> GetByEmailAsync(string email);
        Task<User?> GetByIdAsync(int id);
        Task<Role?> GetRoleByNameAsync(string roleName);
        Task AddAsync(User user);
        Task SaveChangesAsync();
        Task<List<User>> GetAllUsersAsync();
        Task<List<User>> SearchUsersAsync(string searchTerm);
        Task<bool> LicenceNumberExistsAsync(string licenceNumber, int exceptUserId);
        // get users with specific role. [their IDs]
        Task<List<int>> GetActiveUserIdsByRoleAsync(string roleName);
        Task<List<User>> GetDriversAsync();
        Task<User?> GetByResetTokenHashAsync(string tokenHash);
    }
}
