using DocumentQA.API.DTOs.Chat;

namespace DocumentQA.API.Services;

public interface IChatService
{
    Task<ChatResponseDto> SendMessageAsync(Guid userId, SendMessageDto dto);
    Task<List<ConversationDto>> GetConversationsAsync(Guid userId);
    Task<List<MessageDto>> GetConversationMessagesAsync(Guid userId, Guid conversationId);
    Task DeleteConversationAsync(Guid userId, Guid conversationId);
}
