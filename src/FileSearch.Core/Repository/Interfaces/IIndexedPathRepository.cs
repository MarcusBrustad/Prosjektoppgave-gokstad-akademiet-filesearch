using FileSearch.Core.Models;

namespace FileSearch.Core.Repository.Interfaces;

public interface IIndexedPathRepository : IBaseRepository<IndexedPath>
{
    Task<IEnumerable<IndexedPath>> GetTitlesLinkedToContentAsync(Guid contentHashId);
    Task DeleteMultipleAsync(IEnumerable<IndexedPath> titles);
    Task<IndexedPath?> GetByPath(string filePath);
}