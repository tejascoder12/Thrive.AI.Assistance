using AIAssistant.DAL.Model;

namespace AIAssistant.DAL.Repositories
{
    public interface IUserRepository : IGenericRepository<User>
    {
        Task<User?> GetByEmailAsync(string email);
        Task<bool> EmailExistsAsync(string email);
        Task AddWeightLogAsync(int userId, double weightKg);
    }
}
