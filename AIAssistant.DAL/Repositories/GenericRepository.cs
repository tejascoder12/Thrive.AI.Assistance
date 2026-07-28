using System.Linq.Expressions;
using AIAssistant.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace AIAssistant.DAL.Repositories
{
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        protected readonly AppDbContext _db;
        protected readonly DbSet<T> _set;

        public GenericRepository(AppDbContext db)
        {
            _db = db;
            _set = db.Set<T>();
        }

        public virtual Task<T?> GetByIdAsync(int id) => _set.FindAsync(id).AsTask();

        public virtual Task<List<T>> GetAllAsync() => _set.AsNoTracking().ToListAsync();

        public virtual Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate)
            => _set.AsNoTracking().Where(predicate).ToListAsync();

        public virtual IQueryable<T> Query() => _set.AsQueryable();

        public virtual async Task<T> AddAsync(T entity)
        {
            await _set.AddAsync(entity);
            return entity;
        }

        public virtual Task UpdateAsync(T entity)
        {
            _set.Update(entity);
            return Task.CompletedTask;
        }

        public virtual Task DeleteAsync(T entity)
        {
            _set.Remove(entity);
            return Task.CompletedTask;
        }

        public virtual Task<int> SaveChangesAsync() => _db.SaveChangesAsync();
    }
}
