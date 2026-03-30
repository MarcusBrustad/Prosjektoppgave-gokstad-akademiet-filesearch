using Elastic.Clients.Elasticsearch;
using FileSearch.Api.Errors;
using FileSearch.Api.Models;
using FileSearch.Api.Repository.Interfaces;

namespace FileSearch.Api.Repository;

public class ElasticsearchFileRepository(ElasticsearchClient es) : IFileRepository
{
    private readonly ElasticsearchClient _es = es;
    
    public async Task<Result<FileDocument>> IndexFileAsync(FileDocument document)
    {
        var response = await _es.IndexAsync(document);
        return response.IsValidResponse
            ? document
            : throw new Exception("Could not index file");
    }

    public async Task<Result<FileDocument>> GetByIdAsync(Guid id)
    {
        var response = await _es.GetAsync<FileDocument>(id);
        return response.Found 
            ?  response.Source! 
            : AppErrors.FileNotFound;
    }

    public async Task<Result<List<FileDocument>>> SearchAsync(string keyword)
    {
        var response = await _es.SearchAsync<FileDocument>(s => s
            .Query(q => q
                .MultiMatch(m => m
                    .Query(keyword)
                )
            )
        );
        return response.IsValidResponse 
            ? response.Documents.ToList() 
            : AppErrors.SearchFailed;
    }
}