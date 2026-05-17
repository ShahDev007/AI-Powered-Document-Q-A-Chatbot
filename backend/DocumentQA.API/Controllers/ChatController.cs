using System.Security.Claims;
using DocumentQA.API.DTOs.Chat;
using DocumentQA.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocumentQA.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChatController(IChatService chatService) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("message")]
    [ProducesResponseType(typeof(ChatResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SendMessage([FromBody] SendMessageDto dto)
    {
        var response = await chatService.SendMessageAsync(UserId, dto);
        return Ok(response);
    }

    [HttpGet("conversations")]
    [ProducesResponseType(typeof(List<ConversationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConversations()
    {
        var conversations = await chatService.GetConversationsAsync(UserId);
        return Ok(conversations);
    }

    [HttpGet("conversations/{id:guid}/messages")]
    [ProducesResponseType(typeof(List<MessageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMessages(Guid id)
    {
        var messages = await chatService.GetConversationMessagesAsync(UserId, id);
        return Ok(messages);
    }

    [HttpDelete("conversations/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteConversation(Guid id)
    {
        await chatService.DeleteConversationAsync(UserId, id);
        return NoContent();
    }
}
