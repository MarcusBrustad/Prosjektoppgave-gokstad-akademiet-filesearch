using FileSearch.Core.Database;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Core.Repository;

public class HashedContentRepository(FilesearchDbContext dbContext) 
    : BaseRepository<HashedContent>(dbContext), IHashedContentRepository
{
    public async Task<HashedContent?> GetHashedContentByHashAsync(string hash)
    {
        return await DbContext.HashedContents.FirstOrDefaultAsync(
            h => h.ContentHash == hash);
    }
}