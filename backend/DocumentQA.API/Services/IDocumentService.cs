using DocumentQA.API.DTOs.Documents;
using Microsoft.AspNetCore.Http;

namespace DocumentQA.API.Services;

public interface IDocumentService
{
    Task<DocumentDto> UploadDocumentAsync(Guid userId, IFormFile file);
    Task<List<DocumentDto>> GetUserDocumentsAsync(Guid userId);
    Task DeleteDocumentAsync(Guid userId, Guid documentId);
}
