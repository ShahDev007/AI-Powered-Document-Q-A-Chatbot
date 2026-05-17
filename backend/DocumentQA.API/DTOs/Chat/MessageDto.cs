namespace DocumentQA.API.DTOs.Chat;

public record MessageDto(
    Guid Id,
    string Role,
    string Content,
    DateTime CreatedAt,
    List<SourceDto> Sources
);
