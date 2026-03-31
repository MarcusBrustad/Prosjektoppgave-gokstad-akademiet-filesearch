using FileSearch.Api.Models;

namespace FileSearch.Api.Repository.Interfaces;

public interface ITitleRepository : IBaseRepository<Title>
{
    Task<IEnumerable<Title>> GetTitlesLinkedToContentAsync(Guid contentHashId);
}