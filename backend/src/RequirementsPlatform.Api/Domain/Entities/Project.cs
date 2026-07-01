using RequirementsPlatform.Api.Domain.Enums;

namespace RequirementsPlatform.Api.Domain.Entities;

/// <summary>
/// A project that groups requirements work (Module 2).
/// </summary>
public class Project
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Customer { get; set; } = string.Empty;

    public string Domain { get; set; } = string.Empty;

    public string TechnologyStack { get; set; } = string.Empty;

    public ProjectStatus Status { get; set; } = ProjectStatus.Active;

    public bool IsArchived { get; set; }

    public Guid CreatedById { get; set; }

    public ApplicationUser? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}
