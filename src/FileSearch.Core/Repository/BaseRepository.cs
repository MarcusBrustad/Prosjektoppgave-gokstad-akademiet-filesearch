using FileSearch.Core.Database;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Core.Repository;

public abstract class BaseRepository<T>(FilesearchDbContext dbContext) : IBaseRepository<T>
    where T: class, IEntity
{
    protected readonly FilesearchDbContext DbContext = dbContext;
    public virtual async Task<T?> GetByIdAsync(Guid id)
    {
        return await DbContext.Set<T>().FindAsync(id);
    }

    public virtual async Task<IEnumerable<T>> GetAllAsync()
    {
        return await DbContext.Set<T>().ToListAsync();
    }

    public virtual async Task<T> CreateAsync(T entity)
    {
        await DbContext.Set<T>().AddAsync(entity);
        await DbContext.SaveChangesAsync();
        return entity;
    }
    
    public virtual async Task<T> UpdateAsync(T entity)
    {
        var trackedEntity = DbContext.Set<T>().Local.FirstOrDefault(e => e.Id == entity.Id);

        if (trackedEntity != null)
        {
            DbContext.Entry(trackedEntity).CurrentValues.SetValues(entity);
            await DbContext.SaveChangesAsync();
            return trackedEntity;
        }
        
        DbContext.Entry(entity).State = EntityState.Modified;
        await DbContext.SaveChangesAsync();
        return entity;
    }

    public virtual async Task DeleteAsync(T entity)
    {
        DbContext.Remove(entity);
        await DbContext.SaveChangesAsync();
    }

    public virtual async Task DeleteManyAsync(IEnumerable<T> entities)
    {
        DbContext.Set<T>().RemoveRange(entities);
        await DbContext.SaveChangesAsync();
    }
    
}