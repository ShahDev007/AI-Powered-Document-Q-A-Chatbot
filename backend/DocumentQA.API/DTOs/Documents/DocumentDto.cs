namespace DocumentQA.API.DTOs.Documents;

public record DocumentDto(
    Guid Id,
    string OriginalFileName,
    string ContentType,
    long FileSize,
    int ChunkCount,
    string Status,
    string? ErrorMessage,
    DateTime UploadedAt
);
