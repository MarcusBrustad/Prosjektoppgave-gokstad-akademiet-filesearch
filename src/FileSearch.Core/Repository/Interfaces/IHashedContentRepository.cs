using FileSearch.Core.Models;

namespace FileSearch.Core.Repository.Interfaces;

public interface IHashedContentRepository : IBaseRepository<HashedContent>
{
    Task<HashedContent?> GetHashedContentByHashAsync(string hash);
}