using System.Threading.Tasks;
using Server.Models;

namespace Server.Database
{
    public interface IUserRepository
    {
        Task<User> GetUserByEmailAsync(string email);
        Task<User> GetUserByIdAsync(string id);
        Task CreateUserAsync(User user);
        Task ReplaceUserAsync(User user);
        Task EnsureIndexesAsync();
    }
}
