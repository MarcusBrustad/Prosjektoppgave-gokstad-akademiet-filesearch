using FileSearch.Core.Configuration;
using FileSearch.Core.Database;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Core.Repository;

public class IndexingOptionsRepository(FilesearchDbContext context) : IIndexingOptionsRepository
{
	public async Task<IndexingOptions?> GetLatestAsync()
	{
		var entity = await context.IndexingOptions
			.OrderBy(x => x.Id)
			.FirstOrDefaultAsync();
		return entity is null ? null : IndexingOptions.FromEntity(entity);
	}

	public async Task UpsertAsync(IndexingOptions options)
	{
		var entity = await context.IndexingOptions
			.OrderBy(x => x.Id)
			.FirstOrDefaultAsync();
		
		if (entity is null)
			await context.IndexingOptions.AddAsync(IndexingOptionsEntity.FromOptions(options));
		else
			entity.Update(options);
		await context.SaveChangesAsync();
	}
}