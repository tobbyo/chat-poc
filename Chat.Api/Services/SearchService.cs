using Chat.Core.Models;
using System.Text.Json;

namespace Chat.Api.Services;

public sealed class SearchService
{
    private readonly HttpClient _http;
    private readonly string _endpoint;
    private readonly string _indexName;
    private readonly ILogger<SearchService> _logger;

    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public SearchService(HttpClient http, IConfiguration cfg, ILogger<SearchService> logger)
    {
        _http = http;
        _http.DefaultRequestHeaders.Add("api-key", cfg["Search:ApiKey"]);
        _endpoint = cfg["Search:Endpoint"]!.TrimEnd('/');
        _indexName = cfg["Search:IndexName"]!;
        _logger = logger;
    }

    public async Task<SearchResult[]> HybridAsync(
       string query,
       float[]? queryVector,
       int k = 8,
       CancellationToken ct = default)
    {
        // If vector is provided, do hybrid; else keyword-only.
        object body = (queryVector is not null)
            ? new
            {
                search = query,
                //vector = new { value = queryVector, fields = "text_vector", k },
                vectorQueries = new[] { 
                    new { kind = "vector", vector = queryVector, fields = "text_vector", k }
                },
                select = "chunk,title,chunk_id,parent_id",
                top = k
            }
            : new
            {
                search = query,
                select = "chunk,title,chunk_id,parent_id",
                top = k
            };

        var url = $"{_endpoint}/indexes/{_indexName}/docs/search?api-version=2024-07-01";
        using var resp = await _http.PostAsJsonAsync(url, body, JsonOpts, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var err = await resp.Content.ReadAsStringAsync(ct);
            _logger.LogError("Search 400/404: {Status} {Body}", (int)resp.StatusCode, err);
        }
        resp.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        return doc.RootElement.GetProperty("value").EnumerateArray()
            .Select(hit => new SearchResult
            {
                Chunk = hit.GetProperty("chunk").GetString() ?? "",
                Title = hit.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "",
                Score = hit.TryGetProperty("@search.score", out var s) ? s.GetDouble() : 0d,
                ChunkId = hit.TryGetProperty("chunk_id", out var cid) ? cid.GetString() ?? "" : "",
                ParentId = hit.TryGetProperty("parent_id", out var pid) ? pid.GetString() ?? "" : ""
            })
            .ToArray();
    }
}
