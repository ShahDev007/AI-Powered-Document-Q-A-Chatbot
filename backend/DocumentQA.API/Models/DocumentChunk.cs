namespace DocumentQA.API.Models;

public class DocumentChunk
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DocumentId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string EmbeddingJson { get; set; } = string.Empty;
    public int ChunkIndex { get; set; }
    public int PageNumber { get; set; }

    public Document Document { get; set; } = null!;
    public ICollection<MessageSource> MessageSources { get; set; } = new List<MessageSource>();
}
