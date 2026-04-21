using FileSearch.Core.Models;

namespace FileSearch.Core.Repository.Interfaces;

public interface ITitleRepository : IBaseRepository<IndexedPath>
{
    Task<IEnumerable<IndexedPath>> GetTitlesLinkedToContentAsync(Guid contentHashId);
    Task DeleteMultipleAsync(IEnumerable<IndexedPath> titles);
}