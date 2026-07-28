using AIAssistant.DAL.Data;
using AIAssistant.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.DAL.Repositories
{
    public class RefreshTokenRepository : GenericRepository<RefreshToken>, IRefreshTokenRepository
    {
        public RefreshTokenRepository(AppDbContext db) : base(db) { }

        public Task<RefreshToken?> GetByTokenAsync(string token)
            => _set.Include(rt => rt.User).FirstOrDefaultAsync(rt => rt.Token == token);
    }
}
