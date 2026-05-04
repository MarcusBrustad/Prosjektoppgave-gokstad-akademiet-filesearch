using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.Core.Search;
using Elastic.Clients.Elasticsearch.QueryDsl;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;

namespace FileSearch.Core.Repository;

public class ElasticsearchFileRepository(ElasticsearchClient es) : IElasticsearchFileRepository
{
    private const string AttachmentPipeline = "attachment_pipeline";
    
    // public async Task<FileDocument> IndexFileAsync(FileDocument document)
    // {
    //     var response = await es.IndexAsync(document, i =>
    //     {
    //         i.Id(document.Id);
    //         if (document.Data is not null)
    //             i.Pipeline(AttachmentPipeline);
    //     });
    //     return response.IsValidResponse
    //         ? document
    //         : throw new Exception("Could not index file");
    // }

    public async Task<FileDocument> IndexFileAsync(FileDocument document)
    {
        var response = await es.IndexAsync(document, i =>
        {
            i.Id(document.Id);
            if (document.Data is not null)
                i.Pipeline(AttachmentPipeline);
        });

        if (!response.IsValidResponse)
        {
            var debugInfo = response.DebugInformation;
            var serverError = response.ElasticsearchServerError?.ToString() ?? "ingen server error";
            throw new Exception($"Could not index file. Server error: {serverError} | Debug: {debugInfo}");
        }

        return document;
    }
    public async Task<FileDocument?> GetByIdAsync(string id)
    {
        var response = await es.GetAsync<FileDocument>(id);
        return response.Found 
            ?  response.Source! 
            : null;
    }
    
    public async Task<List<FileSearchResult>> SearchAsync(string keyword)
    {
        bool multiple = !string.IsNullOrWhiteSpace(keyword) && keyword.Any(char.IsWhiteSpace);
        var response = await es.SearchAsync<FileDocument>(s => s
            .Size(5)
            .Query(q => q
                .MultiMatch(m => m
                    .Query(keyword)
                    .Fields(new Field[] {
                        "content",
                        "attachment.content",
                    })
                    .Type(TextQueryType.MostFields)
                    .Operator(Operator.Or)
                    .MinimumShouldMatch(multiple ? "90%" : "100%")
                )
            )
            .Highlight(h => h
                .FragmentSize(450)
                .NumberOfFragments(2)
                .Fields(f => f
                    .Add("content", new HighlightFieldDescriptor<FileDocument>())
                    .Add("attachment.content", new HighlightFieldDescriptor<FileDocument>())
                )
            )
        );
        
        if (!response.IsValidResponse)
            throw new Exception($"Search failed: {response.DebugInformation}");
        
        var maxScore = response.MaxScore ?? 0;
        return response.Hits
            .Where(hit => hit.Score > maxScore * 0.6)
            .Select(hit => {
                var highlights = hit.Highlight?.Select(kvp =>
                HighlightEntry.Create(kvp.Key, kvp.Value.ToList())
                ).ToList() ?? [];
                
                return FileSearchResult.Create(hit.Source!, highlights, hit.Score);
            }).ToList();
    }

    public async Task<List<FileDocument>> GetAllAsync()
    {
        var response = await es.SearchAsync<FileDocument>(s => s
            .Query(q => q.MatchAll(new MatchAllQuery()))
            .Size(10_000)
        );
        
        if (!response.IsValidResponse)
            throw new Exception($"Failed to get all documents: {response.DebugInformation}");
        
        return response.Documents.ToList();
    }
    
    public async Task AddPathAsync(string id, string newPath)
    {
        var response = await es.UpdateByQueryAsync<FileDocument>(u => u
            .Query(q => q
                .Term(t => t
                    .Field(f => f.Id)
                    .Value(id))
            )
            .Script(s => s
                .Source(
                    "if (!ctx._source.paths.contains(params.newPath)) {ctx._source.paths.Add(params.newPath) }")
                .Params(p => p.Add("newPath", newPath))
            )
            .Refresh()
        );

        if (!response.IsValidResponse)
            throw new Exception($"Update failed: {response.DebugInformation}");
    }

    public async Task DeletePathAsync(string id, string path)
    {
        var response = await es.UpdateByQueryAsync<FileDocument>(u => u
            .Query(q => q
                .Term(t => t
                    .Field(f => f.Id)
                    .Value(id))
            )
            .Script(s => s
                .Source(
                    "if (ctx._source.paths != null) {ctx._source.paths.removeIf(item -> item == params.target);}")
                .Params(p => p.Add("target", path))
            )
            .Refresh()
        );
        
        if (!response.IsValidResponse)
            throw new Exception($"Delete failed: {response.DebugInformation}");
    }

    public async Task DeleteFileAsync(string id)
    {
        var response = await es.DeleteByQueryAsync<FileDocument>(d => d
            .Query(q => q
                .Term(t => t
                    .Field(f => f.Id)
                    .Value(id))
            )
            .Refresh()
        );
    }

    public async Task DeleteManyAsync(IEnumerable<string> ids)
    {
        var response = await es.BulkAsync(b => b
            .DeleteMany(ids)
        );
        
        if (!response.IsValidResponse)
            throw new Exception($"Delete failed: {response.DebugInformation}");
    }
}