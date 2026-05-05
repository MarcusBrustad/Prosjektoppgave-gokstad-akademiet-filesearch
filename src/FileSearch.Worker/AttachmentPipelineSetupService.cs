using FileSearch.Core.Configuration;
using Microsoft.Extensions.Options;

namespace FileSearch.Worker;

public class AttachmentPipelineSetupService(
    IOptions<ElasticsearchOptions> options,
    ILogger<AttachmentPipelineSetupService> logger) : IHostedService
{
    private const string PipelineJson = """
        {
          "description": "Extract text from binary files via Apache Tika",
          "processors": [
            {
              "attachment": {
                "field": "data",
                "target_field": "attachment",
                "indexed_chars": -1,
                "remove_binary": true
              }
            }
          ]
        }
        """;

    private const string IndexMappingJson = """
        {
          "settings": {
            "analysis": {
              "analyzer": {
                "ngram_analyzer": {
                  "type": "custom",
                  "tokenizer": "content_tokenizer",
                  "filter": ["lowercase"]
                },
                "tittel_analyzer": {
                  "type": "custom",
                  "tokenizer": "tittel_tokenizer",
                  "filter": ["lowercase"]
                }
              },
              "tokenizer": {
                "content_tokenizer": { "type": "ngram", "min_gram": 3, "max_gram": 3 },
                "tittel_tokenizer":  { "type": "ngram", "min_gram": 3, "max_gram": 4 }
              }
            }
          },
          "mappings": {
            "properties": {
              "paths":   { 
                "type": "text", 
                "analyzer": "tittel_analyzer"
              },
              "content": { 
                "type": "text", 
                "analyzer": "ngram_analyzer",
                "fields" : {
                  "raw" : {
                    "type": "text",
                    "analyzer" : "standard"
                  }
                }
              },
              "attachment": {
                "properties": {
                  "content": { 
                    "type": "text", 
                    "analyzer": "ngram_analyzer",
                    "fields" : {
                      "raw" : {
                        "type": "text",
                        "analyzer" : "standard"
                       }
                     } 
                  },
                  "content_type": { "type": "keyword" },
                  "language":     { "type": "keyword" }
                }
              },
              "uploaded_at":   { "type": "date" }
            }
          }
        }
        """;

    public async Task StartAsync(CancellationToken ct)
    {
        var esOptions = options.Value;
        using var httpClient = new HttpClient { BaseAddress = new Uri(esOptions.Url) };

        await WaitForElasticsearchAsync(httpClient, ct);
        await EnsurePipelineAsync(httpClient, ct);
        await EnsureIndexAsync(httpClient, esOptions.DefaultIndex, ct);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task WaitForElasticsearchAsync(HttpClient httpClient, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var response = await httpClient.GetAsync("/", cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    logger.LogInformation("Elasticsearch er klar.");
                    return;
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Venter på Elasticsearch...");
            }

            await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
        }
    }

    private async Task EnsurePipelineAsync(HttpClient httpClient, CancellationToken cancellationToken)
    {
        using var content = new StringContent(PipelineJson, System.Text.Encoding.UTF8, "application/json");
        var response = await httpClient.PutAsync("/_ingest/pipeline/attachment_pipeline", content, cancellationToken);
        if (response.IsSuccessStatusCode)
            logger.LogInformation("Attachment pipeline klar.");
        else
            logger.LogWarning("Klarte ikke opprette attachment pipeline: {Status}", response.StatusCode);
    }

    private async Task EnsureIndexAsync(HttpClient httpClient, string indexName, CancellationToken cancellationToken)
    {
        var checkResponse = await httpClient.SendAsync(
            new HttpRequestMessage(HttpMethod.Head, $"/{indexName}"), cancellationToken);

        if (checkResponse.IsSuccessStatusCode)
        {
            logger.LogInformation("ES-indeks '{Index}' eksisterer allerede.", indexName);
            return;
        }

        using var content = new StringContent(IndexMappingJson, System.Text.Encoding.UTF8, "application/json");
        var createResponse = await httpClient.PutAsync($"/{indexName}", content, cancellationToken);
        if (createResponse.IsSuccessStatusCode)
            logger.LogInformation("ES-indeks '{Index}' opprettet.", indexName);
        else
            logger.LogWarning("Klarte ikke opprette ES-indeks '{Index}': {Status}", indexName, createResponse.StatusCode);
    }
}