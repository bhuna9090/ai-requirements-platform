namespace RequirementsPlatform.Api.Domain.Entities;

/// <summary>
/// A single uploaded version of a document, including the extracted text (Module 3).
/// </summary>
public class DocumentVersion
{
    public Guid Id { get; set; }

    public Guid DocumentId { get; set; }

    public Document? Document { get; set; }

    public int VersionNumber { get; set; }

    /// <summary>Original file name provided by the uploader.</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>Name of the file as stored on disk.</summary>
    public string StoredFileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public int PageCount { get; set; }

    public string? ExtractedText { get; set; }

    public Guid UploadedById { get; set; }

    public ApplicationUser? UploadedBy { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
