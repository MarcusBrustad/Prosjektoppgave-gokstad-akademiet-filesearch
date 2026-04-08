using FileSearch.Api.Database;
using FileSearch.Api.Models;
using FileSearch.Api.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Api.Repository;

public class HashedContentRepository(FilesearchDbContext dbContext) 
    : BaseRepository<HashedContent>(dbContext), IHashedContentRepository
{
    public async Task<HashedContent?> GetHashedContentByHash(string hash)
    {
        return await DbContext.HashedContents.FirstOrDefaultAsync(
            h => h.ContentHash == hash);
    }
}