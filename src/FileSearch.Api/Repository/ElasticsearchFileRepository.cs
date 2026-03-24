using Elastic.Clients.Elasticsearch;
using FileSearch.Api.Models;

namespace FileSearch.Api.Repository;

public class ElasticsearchFileRepository(ElasticsearchClient es) : IFileRepository
{
    private readonly ElasticsearchClient _es = es;
    
    public async Task<FileDocument> IndexFileAsync(FileDocument entity)
    {
        throw new NotImplementedException();
    }

    public async Task<FileDocument> GetByIdAsync(Guid id)
    {
        throw new NotImplementedException();
    }

    public async Task<IEnumerable<FileDocument>> SearchAsync(string keyword)
    {
        throw new NotImplementedException();
    }
}