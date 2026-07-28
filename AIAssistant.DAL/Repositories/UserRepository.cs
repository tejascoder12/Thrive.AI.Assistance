using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.DAL.Repositories
{
    public class UserRepository : GenericRepository<User>, IUserRepository
    {
        public UserRepository(AppDbContext db) : base(db) { }

        public Task<User?> GetByEmailAsync(string email)
            => _set.FirstOrDefaultAsync(u => u.Email == email);

        public Task<bool> EmailExistsAsync(string email)
            => _set.AnyAsync(u => u.Email == email);

        public Task AddWeightLogAsync(int userId, double weightKg)
        {
            _db.WeightLogs.Add(new WeightLog { UserId = userId, WeightKg = weightKg });
            return Task.CompletedTask;
        }
    }
}
