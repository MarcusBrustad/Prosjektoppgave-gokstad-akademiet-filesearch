using FileSearch.Core.Models;

namespace FileSearch.Core.Repository.Interfaces;

public interface ITitleRepository : IBaseRepository<Title>
{
    Task<IEnumerable<Title>> GetTitlesLinkedToContentAsync(Guid contentHashId);
    Task DeleteMultipleAsync(IEnumerable<Title> titles);
}