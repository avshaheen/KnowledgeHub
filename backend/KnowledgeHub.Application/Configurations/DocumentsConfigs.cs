using System.ComponentModel.DataAnnotations;

namespace KnowledgeHub.Application.Configurations;

/// <summary>Settings from the "Documents" section of appsettings.json.</summary>
public class DocumentsConfigs
{
    public const string SectionName = "Documents";

    /// <summary>Where uploaded files are saved (relative to the project folder).</summary>
    [Required]
    public string UploadFolder { get; set; } = "App_Data/uploads";

    /// <summary>The example company documents (one sub-folder per department, e.g. SampleDocuments/HR).</summary>
    [Required]
    public string SampleFolder { get; set; } = "SampleDocuments";

    [Range(1, 50)]
    public int MaxFileSizeMb { get; set; } = 25;

    /// <summary>How many words go into one chunk.</summary>
    [Range(50, 2000)]
    public int ChunkSizeWords { get; set; } = 200;

    /// <summary>How many words two neighbouring chunks share, so sentences aren't cut in half.</summary>
    [Range(0, 500)]
    public int ChunkOverlapWords { get; set; } = 40;
}
