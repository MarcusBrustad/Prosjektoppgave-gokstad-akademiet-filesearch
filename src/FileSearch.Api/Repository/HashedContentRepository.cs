using FileSearch.Api.DataBase;
using FileSearch.Api.Models;
using FileSearch.Api.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Api.Repository;

public class HashedContentRepository(FilesearchDbContext dbContext) 
    : BaseRepository<HashedContent>(dbContext), IHashedContentRepository
{
    public async Task<bool> HashContentExists(string hash)
    {
        return await DbContext.HashedContents.AnyAsync(h => h.ContentHash == hash);
    }
}