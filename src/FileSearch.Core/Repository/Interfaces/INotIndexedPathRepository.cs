using FileSearch.Core.Models;

namespace FileSearch.Core.Repository.Interfaces;

public interface INotIndexedPathRepository : IBaseRepository<NotIndexedPath>
{
    public Task<NotIndexedPath?> GetByPathAsync(string filePath);
    public Task<List<NotIndexedPath>> GetByPathsAsync(IEnumerable<string> filePaths);
    public Task<List<NotIndexedPath>> GetAllByTypeAsync(NotIndexedPathType type);
    
}