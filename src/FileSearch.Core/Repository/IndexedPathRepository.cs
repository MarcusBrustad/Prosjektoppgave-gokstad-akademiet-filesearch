using FileSearch.Core.Database;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Core.Repository;

public class IndexedPathRepository(FilesearchDbContext dbContext)
    : BaseRepository<IndexedPath>(dbContext), IIndexedPathRepository
{
    public async Task<IEnumerable<IndexedPath>> GetPathsLinkedToContentAsync(Guid contentHashId)
    {
        return await DbContext.IndexedPaths.Where(t => t.HashedContentId == contentHashId).ToListAsync();
    }

    public async Task DeleteMultipleAsync(IEnumerable<IndexedPath> paths)
    {
        DbContext.IndexedPaths.RemoveRange(paths);
        await DbContext.SaveChangesAsync();
    }

    public async Task<IndexedPath?> GetByPathAsync(string filePath)
    {
        return await DbContext.IndexedPaths.FirstOrDefaultAsync(iP => iP.FilePath == filePath);
    }

    public async Task<List<IndexedPath>> GetByBasePathAsync(string basePath)
    {
        return await DbContext.IndexedPaths.Where(p => p.FilePath.StartsWith(basePath)).ToListAsync();
    }
}