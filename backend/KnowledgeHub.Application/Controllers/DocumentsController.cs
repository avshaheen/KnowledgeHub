using KnowledgeHub.Application.Extensions;
using KnowledgeHub.Application.Models.RequestModels;
using KnowledgeHub.Application.Models.ResponseModels;
using KnowledgeHub.Application.Services;
using KnowledgeHub.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace KnowledgeHub.Application.Controllers;

/// <summary>
/// Company documents. Everyone logged in can list and open the documents they may see;
/// only admins can upload, re-process and delete.
/// </summary>
[Route("api/[controller]")]
[ApiController]
public class DocumentsController : ControllerBase
{
    private const long MaxUploadBytes = 30L * 1024 * 1024; // a bit above Documents:MaxFileSizeMb

    private readonly IDocumentService documentService;

    public DocumentsController(IDocumentService documentService)
    {
        this.documentService = documentService;
    }

    // GET api/documents   -> only the ones the current user may see
    [HttpGet]
    public Task<List<DocumentVM>> GetAll(CancellationToken cancellationToken)
        => documentService.GetAllAsync(cancellationToken);

    // GET api/documents/departments   -> the choices for "Who can see this?"
    [HttpGet("departments")]
    public string[] GetDepartments() => Departments.DocumentVisibility;

    // POST api/documents   (multipart/form-data: "file" + "department")
    [HttpPost]
    [Authorize(Policy = Policies.Admin)]
    [RequestSizeLimit(MaxUploadBytes)]
    public Task<DocumentVM> Upload([FromForm] UploadDocumentVM model, CancellationToken cancellationToken)
        => documentService.UploadAsync(model, cancellationToken);

    // POST api/documents/samples   -> adds the files from the SampleDocuments folder
    [HttpPost("samples")]
    [Authorize(Policy = Policies.Admin)]
    public async Task<object> AddSamples(CancellationToken cancellationToken)
        => new { added = await documentService.AddSamplesAsync(cancellationToken) };

    // POST api/documents/{id}/reprocess
    [HttpPost("{id:guid}/reprocess")]
    [Authorize(Policy = Policies.Admin)]
    public Task<DocumentVM> Reprocess(Guid id, CancellationToken cancellationToken)
        => documentService.ReprocessAsync(id, cancellationToken);

    // DELETE api/documents/{id}
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.Admin)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await documentService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    // GET api/documents/{id}/file   -> the original file (404 if the user may not see it)
    [HttpGet("{id:guid}/file")]
    public async Task<IActionResult> GetFile(Guid id, CancellationToken cancellationToken)
    {
        var (content, fileName, contentType) = await documentService.GetFileAsync(id, cancellationToken);

        var disposition = new ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(fileName);
        Response.Headers.ContentDisposition = disposition.ToString();

        return File(content, contentType, enableRangeProcessing: true);
    }
}
