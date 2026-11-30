using Domain.Entities;

namespace rukpokwufestivalapi.Domain.Repositories
{
    public interface IUserRepository
    {
        Task<ApplicationUser?> GetByIdAsync(string id);
        Task<List<ApplicationUser>> GetAllAsync();
        // Custom queries
        Task<List<ApplicationUser>> GetActiveUsersAsync();
        Task<List<ApplicationUser>> GetUsersByRoleAsync(string role);
        Task<List<ApplicationUser>> SearchUsersAsync(string searchTerm);
        Task<ApplicationUser?> GetByEmailAsync(string email);
        Task<bool> UpdateUserStatusAsync(string userId, bool isActive);
        Task<int> GetTotalUserCountAsync();
        Task<List<ApplicationUser>> GetPagedUsersAsync(int page, int pageSize);

        Task CreateAsync(ApplicationUser user);
        Task DeleteAsync(string id);
        Task UpdateAsync(ApplicationUser user);

    }

}
