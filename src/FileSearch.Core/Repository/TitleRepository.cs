using FileSearch.Core.Database;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Core.Repository;

public class TitleRepository(FilesearchDbContext dbContext)
    : BaseRepository<IndexedPath>(dbContext), ITitleRepository
{
    public async Task<IEnumerable<IndexedPath>> GetTitlesLinkedToContentAsync(Guid contentHashId)
    {
        return await DbContext.Titles.Where(t => t.HashedContentId == contentHashId).ToListAsync();
    }

    public async Task DeleteMultipleAsync(IEnumerable<IndexedPath> titles)
    {
        DbContext.Titles.RemoveRange(titles);
        await DbContext.SaveChangesAsync();
    }
}