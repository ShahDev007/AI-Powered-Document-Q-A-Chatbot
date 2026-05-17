using System.ComponentModel.DataAnnotations;

namespace DocumentQA.API.DTOs.Chat;

public record SendMessageDto(
    Guid? ConversationId,
    [Required, MinLength(1)] string Question
);
