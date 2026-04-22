using FileSearch.Core.Models;

namespace FileSearch.Core.Repository.Interfaces;

public interface INotIndexedPathRepository : IBaseRepository<NotIndexedPath>
{
    public Task<NotIndexedPath?> GetByPath(string filePath);
    public Task<List<NotIndexedPath>> GetByPaths(IEnumerable<string> filePaths);
    public Task<List<NotIndexedPath>> GetAllByType(NotIndexedPathType type);
    
}