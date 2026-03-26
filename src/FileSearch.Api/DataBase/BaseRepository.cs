using Microsoft.EntityFrameworkCore;

namespace FileSearch.Api.DataBase;

public abstract class BaseRepository<T>(FilesearchDbContext dbContext) : IBaseRepository<T>
    where T: class
{
    public virtual async Task<T?> GetByIdAsync(Guid id)
    {
        return await dbContext.Set<T>().FindAsync(id);
        
    }

    public virtual async Task<IEnumerable<T>> GetAllAsync()
    {
        return await dbContext.Set<T>().ToListAsync();
    }

    public virtual async Task<T> CreateAsync(T entity)
    {
        await dbContext.Set<T>().AddAsync(entity);
        await dbContext.SaveChangesAsync();
        return entity;
    }
}