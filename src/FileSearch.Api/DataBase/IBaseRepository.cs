namespace FileSearch.Api.DataBase;

public interface IBaseRepository<T> 
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<T> CreateAsync(T entity);
}