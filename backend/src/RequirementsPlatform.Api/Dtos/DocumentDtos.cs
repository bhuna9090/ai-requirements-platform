using System.ComponentModel.DataAnnotations;
using RequirementsPlatform.Api.Domain.Enums;

namespace RequirementsPlatform.Api.Dtos;

public record UploadDocumentRequest(
    [Required] Guid ProjectId,
    string? Name,
    DocumentType Type);

public record DocumentVersionDto(
    Guid Id,
    int VersionNumber,
    string FileName,
    string ContentType,
    long SizeBytes,
    int PageCount,
    Guid UploadedById,
    string UploadedByName,
    DateTime UploadedAt);

public record DocumentDto(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    string Name,
    DocumentType Type,
    DocumentStatus Status,
    DateTime CreatedAt,
    int LatestVersionNumber,
    Guid? LatestVersionId,
    int VersionCount,
    string UploadedByName,
    DateTime UploadedAt);

public record DocumentDetailDto(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    string Name,
    DocumentType Type,
    DocumentStatus Status,
    DateTime CreatedAt,
    IReadOnlyList<DocumentVersionDto> Versions);

public record DocumentPreviewDto(
    Guid DocumentId,
    string DocumentName,
    int VersionNumber,
    int PageCount,
    DocumentStatus Status,
    string Text);
