using FileSearch.Core.Configuration;

namespace FileSearch.Core.Repository.Interfaces;

public interface IIndexingOptionsRepository
{
	Task<IndexingOptions?> GetLatestAsync();
	Task UpsertAsync(IndexingOptions options);
}