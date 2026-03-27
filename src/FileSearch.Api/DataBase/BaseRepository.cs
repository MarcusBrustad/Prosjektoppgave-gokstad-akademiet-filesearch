using Microsoft.EntityFrameworkCore;

namespace FileSearch.Api.DataBase;

public abstract class BaseRepository<T>(FilesearchDbContext dbContext) : IBaseRepository<T>
    where T: class, IEntity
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
    
    public virtual async Task<T> UpdateAsync(T entity)
    {
        dbContext.Entry(entity).State = EntityState.Modified;
        await dbContext.SaveChangesAsync();
        return entity;
    }

    public virtual async Task<T> DeleteAsync(T entity)
    {
        dbContext.Remove(entity);
        await dbContext.SaveChangesAsync();
        return entity;
    }
    
}