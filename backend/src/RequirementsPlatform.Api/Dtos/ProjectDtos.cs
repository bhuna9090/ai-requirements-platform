using System.ComponentModel.DataAnnotations;
using RequirementsPlatform.Api.Domain.Enums;

namespace RequirementsPlatform.Api.Dtos;

public record CreateProjectRequest(
    [Required, MaxLength(200)] string Name,
    string Description,
    [MaxLength(200)] string Customer,
    [MaxLength(200)] string Domain,
    [MaxLength(500)] string TechnologyStack,
    ProjectStatus Status);

public record UpdateProjectRequest(
    [Required, MaxLength(200)] string Name,
    string Description,
    [MaxLength(200)] string Customer,
    [MaxLength(200)] string Domain,
    [MaxLength(500)] string TechnologyStack,
    ProjectStatus Status);

public record ProjectDto(
    Guid Id,
    string Name,
    string Description,
    string Customer,
    string Domain,
    string TechnologyStack,
    ProjectStatus Status,
    bool IsArchived,
    Guid CreatedById,
    string CreatedByName,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
