using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.Core.Search;
using Elastic.Clients.Elasticsearch.QueryDsl;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;

namespace FileSearch.Core.Repository;

public class ElasticsearchFileRepository(ElasticsearchClient es) : IElasticsearchFileRepository
{
    private const string AttachmentPipeline = "attachment_pipeline";

    public async Task<FileDocument> IndexFileAsync(FileDocument document)
    {
        var response = await es.IndexAsync(document, i =>
        {
            if (document.Data is not null)
                i.Pipeline(AttachmentPipeline);
        });

        if (!response.IsValidResponse)
        {
            var debugInfo = response.DebugInformation;
            var serverError = response.ElasticsearchServerError?.ToString() ?? "ingen server error";
            throw new InvalidOperationException($"Could not index file. Server error: {serverError} | Debug: {debugInfo}");
        }

        return document;
    }
    public async Task<FileDocument?> GetByIdAsync(string id)
    {
        var response = await es.GetAsync<FileDocument>(id);
        if (!response.Found) return null;

        var doc = response.Source!;
        doc.Id = response.Id;
        return doc;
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
            throw new InvalidOperationException($"Search failed: {response.DebugInformation}");

        var maxScore = response.MaxScore ?? 0;
        return response.Hits
            .Where(hit => hit.Score > maxScore * 0.6)
            .Select(hit =>
            {
                var doc = hit.Source!;
                doc.Id = hit.Id!;
                
                var highlights = hit.Highlight?.Select(kvp =>
                HighlightEntry.Create(kvp.Key, kvp.Value.ToList())
                ).ToList() ?? [];

                return FileSearchResult.Create(doc, highlights, hit.Score);
            }).ToList();
    }

    public async Task<List<FileDocument>> GetAllAsync()
    {
        var response = await es.SearchAsync<FileDocument>(s => s
            .Query(q => q.MatchAll(new MatchAllQuery()))
            .Size(10_000)
        );

        if (!response.IsValidResponse)
            throw new InvalidOperationException($"Failed to get all documents: {response.DebugInformation}");

        return response.Hits
            .Select(hit =>
            {
                var doc = hit.Source!;
                doc.Id = hit.Id!;
                return doc;
            })
            .ToList();
    }

    public async Task AddPathAsync(string id, string newPath)
    {
        const int maxAttempts = 3;
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var response = await es.UpdateByQueryAsync<FileDocument>(u => u
                .Query(q => q
                        .Ids(i => i.Values(new Ids(id)))
                )
                .Script(s => s
                    .Source(
                        "if (!ctx._source.paths.contains(params.newPath)) {ctx._source.paths.add(params.newPath) }")
                    .Params(p => p.Add("newPath", newPath))
                )
                .Refresh()
            );

            if (!response.IsValidResponse)
                throw new InvalidOperationException($"Update failed: {response.DebugInformation}");

            if (response.Updated > 0)
                return;

            if (attempt < maxAttempts)
                await Task.Delay(attempt * 200);
        }

        throw new InvalidOperationException(
            $"AddPath: ES-dokument med id='{id}' ikke funnet etter {maxAttempts} forsøk. " +
            $"Dokumentet er enten ikke indeksert ennå eller har feil id.");
    }

    public async Task DeletePathAsync(string id, string path)
    {
        var response = await es.UpdateByQueryAsync<FileDocument>(u => u
            .Query(q => q
                    .Ids(i => i.Values(new Ids(id)))
            )
            .Script(s => s
                .Source(
                    "if (ctx._source.paths != null) {ctx._source.paths.removeIf(item -> item == params.target);}")
                .Params(p => p.Add("target", path))
            )
            .Refresh()
        );

        if (!response.IsValidResponse)
            throw new InvalidOperationException($"Delete failed: {response.DebugInformation}");
    }

    public async Task DeleteFileAsync(string id)
    {
        var response = await es.DeleteByQueryAsync<FileDocument>(d => d
            .Query(q => q
                    .Ids(i => i.Values(new Ids(id)))
                
            )
            .Refresh()
        );
        if (!response.IsValidResponse)
            throw new InvalidOperationException($"Delete failed: {response.DebugInformation}");
    }

    public async Task DeleteManyAsync(IEnumerable<string> ids)
    {
        var response = await es.BulkAsync(b => b
            .DeleteMany(ids)
        );

        if (!response.IsValidResponse)
            throw new InvalidOperationException($"Delete failed: {response.DebugInformation}");
    }
}