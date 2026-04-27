using FileSearch.Core.Models;

namespace FileSearch.Core.Repository.Interfaces;

public interface IIndexedPathRepository : IBaseRepository<IndexedPath>
{
    Task<IEnumerable<IndexedPath>> GetPathsLinkedToContentAsync(Guid contentHashId);
    Task DeleteMultipleAsync(IEnumerable<IndexedPath> paths);
    Task<IndexedPath?> GetByPathAsync(string filePath);
    Task<List<IndexedPath>> GetByBasePathAsync(string basePath);
}