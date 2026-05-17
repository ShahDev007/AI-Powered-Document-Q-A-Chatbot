namespace DocumentQA.API.Models;

public class MessageSource
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MessageId { get; set; }
    public Guid DocumentChunkId { get; set; }
    public double SimilarityScore { get; set; }

    public Message Message { get; set; } = null!;
    public DocumentChunk DocumentChunk { get; set; } = null!;
}
