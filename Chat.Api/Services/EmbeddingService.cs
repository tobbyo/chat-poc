using Chat.Core.Interfaces;
using System.Text.Json;

namespace Chat.Api.Services;

public class EmbeddingService : IEmbeddingService
{
    private readonly HttpClient _http;
    private readonly string _endpoint; 
    private readonly string _deployment;

    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public EmbeddingService(HttpClient http, IConfiguration cfg)
    {
        _http = http;
        _http.DefaultRequestHeaders.Add("api-key", cfg["OpenAI:ApiKey"]);
        _endpoint = cfg["OpenAI:Endpoint"]!.TrimEnd('/');
        _deployment = cfg["OpenAI:EmbeddingDeployment"]!;
    }

    public async Task<float[]> EmbedAsync(string text, CancellationToken ct = default)
    {
        var url = $"{_endpoint}/openai/deployments/{_deployment}/embeddings?api-version=2024-10-21";
        var payload = new { input = text };
        using var resp = await _http.PostAsJsonAsync(url, payload, JsonOpts, ct);
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        var arr = doc.RootElement.GetProperty("data")[0]
                       .GetProperty("embedding").EnumerateArray();
        return arr.Select(x => x.GetSingle()).ToArray();
    }
}
