using System.Text.Json;
using DocumentQA.API.Data;
using DocumentQA.API.DTOs.Chat;
using DocumentQA.API.Models;
using Microsoft.EntityFrameworkCore;
using OpenAI;
using OpenAI.Chat;

namespace DocumentQA.API.Services;

public class ChatService(
    ApplicationDbContext context,
    IEmbeddingService embeddingService,
    IConfiguration config,
    ILogger<ChatService> logger) : IChatService
{
    private readonly ChatClient _chatClient = new(
        config["OpenAI:ChatModel"] ?? "gpt-4o",
        config["OpenAI:ApiKey"] ?? throw new InvalidOperationException("OpenAI:ApiKey not configured")
    );

    public async Task<ChatResponseDto> SendMessageAsync(Guid userId, SendMessageDto dto)
    {
        // 1. Get or create conversation
        Conversation conversation;
        if (dto.ConversationId.HasValue)
        {
            conversation = await context.Conversations
                .FirstOrDefaultAsync(c => c.Id == dto.ConversationId && c.UserId == userId)
                ?? throw new KeyNotFoundException("Conversation not found.");
        }
        else
        {
            var title = dto.Question.Length > 60 ? dto.Question[..60] + "…" : dto.Question;
            conversation = new Conversation { UserId = userId, Title = title };
            context.Conversations.Add(conversation);
            await context.SaveChangesAsync();
        }

        // 2. Generate question embedding
        var questionEmbedding = await embeddingService.GenerateEmbeddingAsync(dto.Question);

        // 3. Load user's document chunks with embeddings
        var chunks = await context.DocumentChunks
            .Include(c => c.Document)
            .Where(c => c.Document.UserId == userId && c.Document.Status == DocumentStatus.Ready)
            .AsNoTracking()
            .ToListAsync();

        // 4. Rank by cosine similarity and take top matches
        var topChunks = chunks
            .Select(c =>
            {
                var embedding = JsonSerializer.Deserialize<float[]>(c.EmbeddingJson) ?? [];
                return (Chunk: c, Score: CosineSimilarity(questionEmbedding, embedding));
            })
            .Where(x => x.Score > 0.25)
            .OrderByDescending(x => x.Score)
            .Take(5)
            .ToList();

        // 5. Build context string
        var contextParts = topChunks.Select((x, i) =>
            $"[Source {i + 1}: {x.Chunk.Document.OriginalFileName}]\n{x.Chunk.Content}");
        var context_text = string.Join("\n\n---\n\n", contextParts);

        // 6. Load recent conversation history (last 8 exchanges = 16 messages)
        var history = await context.Messages
            .Where(m => m.ConversationId == conversation.Id)
            .OrderByDescending(m => m.CreatedAt)
            .Take(16)
            .OrderBy(m => m.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        // 7. Build chat messages for GPT-4
        var chatMessages = new List<ChatMessage>();

        var systemPrompt = topChunks.Count > 0
            ? $"""
               You are a helpful AI assistant that answers questions based on document content.
               Use the provided context to answer the user's question accurately.
               Always reference which source document you used (e.g., "According to [filename]...").
               If the context doesn't contain enough information, say so and provide what general knowledge you can.

               Document Context:
               {context_text}
               """
            : """
              You are a helpful AI assistant. The user hasn't uploaded any documents yet, or no relevant documents were found.
              Answer based on your general knowledge and let the user know they can upload documents for more specific answers.
              """;

        chatMessages.Add(ChatMessage.CreateSystemMessage(systemPrompt));

        foreach (var msg in history)
        {
            if (msg.Role == "user")
                chatMessages.Add(ChatMessage.CreateUserMessage(msg.Content));
            else
                chatMessages.Add(ChatMessage.CreateAssistantMessage(msg.Content));
        }

        chatMessages.Add(ChatMessage.CreateUserMessage(dto.Question));

        // 8. Call GPT
        var completion = await _chatClient.CompleteChatAsync(chatMessages);
        var answer = completion.Value.Content[0].Text;

        // 9. Save messages and sources
        var userMessage = new Message
        {
            ConversationId = conversation.Id,
            Role = "user",
            Content = dto.Question
        };

        var assistantMessage = new Message
        {
            ConversationId = conversation.Id,
            Role = "assistant",
            Content = answer
        };

        context.Messages.Add(userMessage);
        context.Messages.Add(assistantMessage);
        conversation.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();

        foreach (var (chunk, score) in topChunks)
        {
            context.MessageSources.Add(new MessageSource
            {
                MessageId = assistantMessage.Id,
                DocumentChunkId = chunk.Id,
                SimilarityScore = score
            });
        }
        await context.SaveChangesAsync();

        var sourceDtos = topChunks.Select(x => new SourceDto(
            ChunkId: x.Chunk.Id,
            DocumentName: x.Chunk.Document.OriginalFileName,
            ContentExcerpt: x.Chunk.Content.Length > 300 ? x.Chunk.Content[..300] + "…" : x.Chunk.Content,
            SimilarityScore: Math.Round(x.Score, 4),
            PageNumber: x.Chunk.PageNumber,
            ChunkIndex: x.Chunk.ChunkIndex
        )).ToList();

        return new ChatResponseDto(
            ConversationId: conversation.Id,
            ConversationTitle: conversation.Title,
            Message: new MessageDto(
                Id: assistantMessage.Id,
                Role: "assistant",
                Content: answer,
                CreatedAt: assistantMessage.CreatedAt,
                Sources: sourceDtos
            )
        );
    }

    public async Task<List<ConversationDto>> GetConversationsAsync(Guid userId)
    {
        return await context.Conversations
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new ConversationDto(
                c.Id,
                c.Title,
                c.CreatedAt,
                c.UpdatedAt,
                c.Messages.Count
            ))
            .ToListAsync();
    }

    public async Task<List<MessageDto>> GetConversationMessagesAsync(Guid userId, Guid conversationId)
    {
        var exists = await context.Conversations
            .AnyAsync(c => c.Id == conversationId && c.UserId == userId);

        if (!exists) throw new KeyNotFoundException("Conversation not found.");

        var messages = await context.Messages
            .Where(m => m.ConversationId == conversationId)
            .Include(m => m.Sources)
                .ThenInclude(s => s.DocumentChunk)
                    .ThenInclude(c => c.Document)
            .OrderBy(m => m.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return messages.Select(m => new MessageDto(
            Id: m.Id,
            Role: m.Role,
            Content: m.Content,
            CreatedAt: m.CreatedAt,
            Sources: m.Sources.Select(s => new SourceDto(
                ChunkId: s.DocumentChunkId,
                DocumentName: s.DocumentChunk.Document.OriginalFileName,
                ContentExcerpt: s.DocumentChunk.Content.Length > 300
                    ? s.DocumentChunk.Content[..300] + "…"
                    : s.DocumentChunk.Content,
                SimilarityScore: Math.Round(s.SimilarityScore, 4),
                PageNumber: s.DocumentChunk.PageNumber,
                ChunkIndex: s.DocumentChunk.ChunkIndex
            )).ToList()
        )).ToList();
    }

    public async Task DeleteConversationAsync(Guid userId, Guid conversationId)
    {
        var conversation = await context.Conversations
            .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId)
            ?? throw new KeyNotFoundException("Conversation not found.");

        context.Conversations.Remove(conversation);
        await context.SaveChangesAsync();
    }

    private static double CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length || a.Length == 0) return 0;

        double dot = 0, magA = 0, magB = 0;
        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }

        var denom = Math.Sqrt(magA) * Math.Sqrt(magB);
        return denom == 0 ? 0 : dot / denom;
    }
}
