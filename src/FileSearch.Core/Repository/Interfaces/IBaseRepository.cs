namespace FileSearch.Core.Repository.Interfaces;

public interface IBaseRepository<T> 
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<T> CreateAsync(T entity);
    Task<T> UpdateAsync(T entity);
    Task DeleteAsync(T entity);
    Task DeleteManyAsync(IEnumerable<T> entities);
}