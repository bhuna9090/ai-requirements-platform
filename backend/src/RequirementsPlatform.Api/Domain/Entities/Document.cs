using RequirementsPlatform.Api.Domain.Enums;

namespace RequirementsPlatform.Api.Domain.Entities;

/// <summary>
/// A named document belonging to a project. Holds one or more versions (Module 3).
/// </summary>
public class Document
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Project? Project { get; set; }

    public string Name { get; set; } = string.Empty;

    public DocumentType Type { get; set; }

    public DocumentStatus Status { get; set; } = DocumentStatus.Uploaded;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<DocumentVersion> Versions { get; set; } = new List<DocumentVersion>();
}
