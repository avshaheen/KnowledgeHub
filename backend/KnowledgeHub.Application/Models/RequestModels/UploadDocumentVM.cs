using System.ComponentModel.DataAnnotations;

namespace KnowledgeHub.Application.Models.RequestModels;

/// <summary>The form of POST api/documents (multipart/form-data: a file + who may see it).</summary>
public class UploadDocumentVM
{
    [Required]
    public IFormFile File { get; set; } = null!;

    /// <summary>"Everyone" or a department, e.g. "HR".</summary>
    [Required]
    public string Department { get; set; } = string.Empty;
}
