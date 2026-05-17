using System.Security.Claims;
using DocumentQA.API.DTOs.Documents;
using DocumentQA.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocumentQA.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DocumentsController(IDocumentService documentService) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    [ProducesResponseType(typeof(List<DocumentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDocuments()
    {
        var documents = await documentService.GetUserDocumentsAsync(UserId);
        return Ok(documents);
    }

    [HttpPost("upload")]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload([FromForm] IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "No file provided." });

        if (file.Length > 50 * 1024 * 1024)
            return BadRequest(new { message = "File size exceeds 50 MB limit." });

        var document = await documentService.UploadDocumentAsync(UserId, file);
        return Accepted(document);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await documentService.DeleteDocumentAsync(UserId, id);
        return NoContent();
    }
}
