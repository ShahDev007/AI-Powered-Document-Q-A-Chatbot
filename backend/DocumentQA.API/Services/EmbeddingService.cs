using OpenAI.Embeddings;

namespace DocumentQA.API.Services;

public class EmbeddingService(IConfiguration config, ILogger<EmbeddingService> logger) : IEmbeddingService
{
    private readonly EmbeddingClient _client = new(
        config["OpenAI:EmbeddingModel"] ?? "text-embedding-3-small",
        config["OpenAI:ApiKey"] ?? throw new InvalidOperationException("OpenAI:ApiKey not configured")
    );

    public async Task<float[]> GenerateEmbeddingAsync(string text)
    {
        var trimmed = text.Length > 8000 ? text[..8000] : text;

        try
        {
            var result = await _client.GenerateEmbeddingAsync(trimmed);
            return result.Value.ToFloats().ToArray();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to generate embedding for text of length {Length}", text.Length);
            throw;
        }
    }
}
