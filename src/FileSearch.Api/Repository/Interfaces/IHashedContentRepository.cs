using FileSearch.Api.Models;

namespace FileSearch.Api.Repository.Interfaces;

public interface IHashedContentRepository : IBaseRepository<HashedContent>
{
    Task<HashedContent?> GetHashedContentByHash(string hash);
}