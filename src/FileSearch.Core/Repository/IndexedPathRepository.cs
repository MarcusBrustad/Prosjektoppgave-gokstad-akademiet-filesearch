using FileSearch.Core.Database;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Core.Repository;

public class IndexedPathRepository(FilesearchDbContext dbContext)
    : BaseRepository<IndexedPath>(dbContext), IIndexedPathRepository
{
    public async Task<IEnumerable<IndexedPath>> GetTitlesLinkedToContentAsync(Guid contentHashId)
    {
        return await DbContext.IndexedPaths.Where(t => t.HashedContentId == contentHashId).ToListAsync();
    }

    public async Task DeleteMultipleAsync(IEnumerable<IndexedPath> titles)
    {
        DbContext.IndexedPaths.RemoveRange(titles);
        await DbContext.SaveChangesAsync();
    }

    public async Task<IndexedPath?> GetByPath(string filePath)
    {
        return await DbContext.IndexedPaths.FirstOrDefaultAsync(iP => iP.FilePath == filePath);
    }
}