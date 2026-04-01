using Elastic.Clients.Elasticsearch;
using FileSearch.Api.Errors;
using FileSearch.Api.Models;
using FileSearch.Api.Repository.Interfaces;

namespace FileSearch.Api.Repository;

public class ElasticsearchFileRepository(ElasticsearchClient es) : IFileRepository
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

    public async Task<List<FileDocument>> SearchAsync(string keyword)
    {
        var response = await es.SearchAsync<FileDocument>(s => s
            .Query(q => q
                .MultiMatch(m => m
                    .Query(keyword)
                )
            )
        );
        return response.IsValidResponse
            ? response.Documents.ToList()
            : throw new Exception("Search failed");
    }
    
    public async Task AddTitleAsync(string contentHash, string newTitle)
    {
        
        var response = await es.UpdateByQueryAsync<FileDocument>(u => u
            .Query(q => q
                .Term(t => t
                    .Field(f => f.ContentHash)
                    .Value(contentHash))
            )
            .Script(s => s
                .Source(
                    "if (!ctx._source.titles.contains(params.newTitle)) {ctx._source.titles.Add(params.newTitle) }")
                .Params(p => p.Add("newTitle", newTitle))
            )
            .Refresh()
        );

        if (!response.IsValidResponse)
            throw new Exception("Update failed");
    }
}