namespace DocumentQA.API.DTOs.Chat;

public record SourceDto(
    Guid ChunkId,
    string DocumentName,
    string ContentExcerpt,
    double SimilarityScore,
    int PageNumber,
    int ChunkIndex
);
