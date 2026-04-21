using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.Core.Search;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;

namespace FileSearch.Core.Repository;

public class ElasticsearchFileRepository(ElasticsearchClient es) : IElasticsearchFileRepository
{
    public async Task<FileDocument> IndexFileAsync(FileDocument document)
    {
        var response = await es.IndexAsync(document);
        return response.IsValidResponse
            ? document
            : throw new Exception("Could not index file");
    }

    public async Task<FileDocument?> GetByIdAsync(Guid id)
    {
        var response = await es.GetAsync<FileDocument>(id);
        return response.Found 
            ?  response.Source! 
            : null;
    }
    
    public async Task<List<FileSearchResult>> SearchAsync(string keyword)
    {
        var response = await es.SearchAsync<FileDocument>(s => s
            .Query(q => q
                .MultiMatch(m => m
                    .Query(keyword)
                )
            )
            .Highlight(h => h
                .Fields(f => f
                    .Add(ff => ff.Content, new HighlightField())
                    .Add(ff => ff.FilePaths, new HighlightField())))
        );
        
        if (!response.IsValidResponse)
            throw new Exception("Search failed");
        
        return response.Hits.Select(hit =>
        {
            var highlights = hit.Highlight?.Select(kvp =>
                HighlightEntry.Create(kvp.Key, kvp.Value.ToList())
            ).ToList() ?? [];

            return FileSearchResult.Create(hit.Source!, highlights, hit.Score);

        }).ToList();
    }
    
    public async Task AddTitleAsync(string hashedContentId, string newTitle)
    {
        
        var response = await es.UpdateByQueryAsync<FileDocument>(u => u
            .Query(q => q
                .Term(t => t
                    .Field(f => f.HashedContentId)
                    .Value(hashedContentId))
            )
            .Script(s => s
                .Source(
                    "if (!ctx._source.titles.contains(params.newTitle)) {ctx._source.titles.Add(params.newTitle) }")
                .Params(p => p.Add("newTitle", newTitle))
            )
            .Refresh()
        );

        if (!response.IsValidResponse)
            throw new Exception($"Update failed: {response.DebugInformation}");
    }

    public async Task DeleteTitleAsync(string contentId, string title)
    {
        var response = await es.UpdateByQueryAsync<FileDocument>(u => u
            .Query(q => q
                .Term(t => t
                    .Field(f => f.HashedContentId)
                    .Value(contentId))
            )
            .Script(s => s
                .Source(
                    "if (ctx._source.titles != null) {ctx._source.titles.removeIf(item -> item == params.target);}")
                .Params(p => p.Add("target", title))
            )
        );
        
        if (!response.IsValidResponse)
            throw new Exception($"Delete failed: {response.DebugInformation}");
    }

    public async Task DeleteFileAsync(string hashedContentId)
    {
        var response = await es.DeleteByQueryAsync<FileDocument>(d => d
            .Query(q => q
                .Term(t => t
                    .Field(f => f.HashedContentId)
                    .Value(hashedContentId))
            )
        );
    }
}