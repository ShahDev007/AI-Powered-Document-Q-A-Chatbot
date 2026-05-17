namespace DocumentQA.API.DTOs.Chat;

public record ChatResponseDto(
    Guid ConversationId,
    string ConversationTitle,
    MessageDto Message
);
