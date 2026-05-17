using System.Text;
using System.Text.Json;
using DocumentQA.API.Data;
using DocumentQA.API.DTOs.Documents;
using DocumentQA.API.Models;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;

namespace DocumentQA.API.Services;

public class DocumentService(
    ApplicationDbContext context,
    IEmbeddingService embeddingService,
    IServiceScopeFactory scopeFactory,
    ILogger<DocumentService> logger) : IDocumentService
{
    public async Task<DocumentDto> UploadDocumentAsync(Guid userId, IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".pdf" or ".txt" or ".md"))
            throw new ArgumentException("Only PDF, TXT, and MD files are supported.");

        var document = new Document
        {
            UserId = userId,
            FileName = $"{Guid.NewGuid()}{extension}",
            OriginalFileName = file.FileName,
            ContentType = file.ContentType,
            FileSize = file.Length,
            Status = DocumentStatus.Processing
        };

        context.Documents.Add(document);
        await context.SaveChangesAsync();

        // Buffer file bytes before returning so the IFormFile isn't disposed
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var fileBytes = ms.ToArray();

        _ = Task.Run(() => ProcessDocumentAsync(document.Id, fileBytes, extension));

        return MapToDto(document);
    }

    private async Task ProcessDocumentAsync(Guid documentId, byte[] fileBytes, string extension)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var embeddings = scope.ServiceProvider.GetRequiredService<IEmbeddingService>();

        var document = await db.Documents.FindAsync(documentId);
        if (document == null) return;

        try
        {
            using var stream = new MemoryStream(fileBytes);
            var fullText = extension == ".pdf" ? ExtractPdfText(stream) : ExtractPlainText(stream);

            if (string.IsNullOrWhiteSpace(fullText))
                throw new InvalidOperationException("No text content could be extracted from the document.");

            var chunks = ChunkText(fullText);

            for (int i = 0; i < chunks.Count; i++)
            {
                var embedding = await embeddings.GenerateEmbeddingAsync(chunks[i]);
                db.DocumentChunks.Add(new DocumentChunk
                {
                    DocumentId = documentId,
                    Content = chunks[i],
                    EmbeddingJson = JsonSerializer.Serialize(embedding),
                    ChunkIndex = i,
                    PageNumber = 1
                });
            }

            document.ChunkCount = chunks.Count;
            document.Status = DocumentStatus.Ready;
            await db.SaveChangesAsync();

            logger.LogInformation("Document {Id} ready: {Count} chunks", documentId, chunks.Count);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process document {Id}", documentId);
            document.Status = DocumentStatus.Failed;
            document.ErrorMessage = ex.Message[..Math.Min(ex.Message.Length, 500)];
            await db.SaveChangesAsync();
        }
    }

    private static string ExtractPdfText(Stream stream)
    {
        var sb = new StringBuilder();
        using var pdf = PdfDocument.Open(stream);
        foreach (var page in pdf.GetPages())
            sb.AppendLine(page.Text);
        return sb.ToString();
    }

    private static string ExtractPlainText(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static List<string> ChunkText(string text, int chunkSize = 800, int overlapSize = 150)
    {
        var chunks = new List<string>();
        var cleanText = text.Replace("\r\n", "\n").Replace("\r", "\n");
        var paragraphs = cleanText.Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
        var currentChunk = new StringBuilder();

        foreach (var paragraph in paragraphs)
        {
            var trimmed = paragraph.Trim();
            if (string.IsNullOrWhiteSpace(trimmed)) continue;

            if (currentChunk.Length + trimmed.Length > chunkSize && currentChunk.Length > 0)
            {
                chunks.Add(currentChunk.ToString().Trim());
                var existing = currentChunk.ToString();
                currentChunk.Clear();
                if (existing.Length > overlapSize)
                    currentChunk.Append(existing[^overlapSize..]).Append(' ');
            }

            currentChunk.Append(trimmed).Append("\n\n");
        }

        if (currentChunk.Length > 0)
            chunks.Add(currentChunk.ToString().Trim());

        // Fallback: split by character window if no paragraph breaks
        if (chunks.Count == 0 && text.Length > 0)
        {
            for (int i = 0; i < text.Length; i += chunkSize - overlapSize)
            {
                var end = Math.Min(i + chunkSize, text.Length);
                chunks.Add(text[i..end].Trim());
                if (end == text.Length) break;
            }
        }

        return chunks.Where(c => !string.IsNullOrWhiteSpace(c)).ToList();
    }

    public async Task<List<DocumentDto>> GetUserDocumentsAsync(Guid userId)
    {
        var documents = await context.Documents
            .Where(d => d.UserId == userId)
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync();

        return documents.Select(MapToDto).ToList();
    }

    public async Task DeleteDocumentAsync(Guid userId, Guid documentId)
    {
        var document = await context.Documents
            .FirstOrDefaultAsync(d => d.Id == documentId && d.UserId == userId)
            ?? throw new KeyNotFoundException("Document not found.");

        context.Documents.Remove(document);
        await context.SaveChangesAsync();
    }

    private static DocumentDto MapToDto(Document d) => new(
        d.Id, d.OriginalFileName, d.ContentType, d.FileSize,
        d.ChunkCount, d.Status.ToString(), d.ErrorMessage, d.UploadedAt
    );
}
