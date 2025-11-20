
namespace Chat.Core.Models;

public sealed class SearchResult
{
    public string Chunk { get; set; } = "";
    public string Title { get; set; } = "";
    public double Score { get; set; }
    public string ChunkId { get; set; } = "";
    public string ParentId { get; set; } = "";
}
