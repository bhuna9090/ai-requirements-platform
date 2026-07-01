using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RequirementsPlatform.Api.Data;
using RequirementsPlatform.Api.Domain.Constants;
using RequirementsPlatform.Api.Domain.Entities;
using RequirementsPlatform.Api.Domain.Enums;
using RequirementsPlatform.Api.Dtos;
using RequirementsPlatform.Api.Services;

namespace RequirementsPlatform.Api.Controllers;

/// <summary>
/// Document management: upload, download, delete, version history, preview (Module 3).
/// </summary>
[ApiController]
[Authorize]
[Route("api/documents")]
public class DocumentsController : ControllerBase
{
    private static readonly string[] AllowedExtensions = { ".pdf", ".docx", ".txt" };
    private const long MaxFileSizeBytes = 20 * 1024 * 1024; // 20 MB

    private readonly AppDbContext _db;
    private readonly IDocumentExtractionService _extractor;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(
        AppDbContext db,
        IDocumentExtractionService extractor,
        IWebHostEnvironment env,
        IConfiguration config,
        ILogger<DocumentsController> logger)
    {
        _db = db;
        _extractor = extractor;
        _env = env;
        _config = config;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DocumentDto>>> GetDocuments([FromQuery] Guid projectId)
    {
        if (projectId == Guid.Empty)
        {
            return BadRequest(new { message = "projectId is required." });
        }

        var documents = await _db.Documents
            .Where(d => d.ProjectId == projectId)
            .Include(d => d.Project)
            .Include(d => d.Versions)
                .ThenInclude(v => v.UploadedBy)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

        return Ok(documents.Select(ToDto));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DocumentDetailDto>> GetDocument(Guid id)
    {
        var document = await _db.Documents
            .Include(d => d.Project)
            .Include(d => d.Versions)
            .ThenInclude(v => v.UploadedBy)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (document is null)
        {
            return NotFound();
        }

        var versions = document.Versions
            .OrderByDescending(v => v.VersionNumber)
            .Select(ToVersionDto)
            .ToList();

        return Ok(new DocumentDetailDto(
            document.Id,
            document.ProjectId,
            document.Project?.Name ?? string.Empty,
            document.Name,
            document.Type,
            document.Status,
            document.CreatedAt,
            versions));
    }

    [HttpGet("{id:guid}/versions")]
    public async Task<ActionResult<IEnumerable<DocumentVersionDto>>> GetVersions(Guid id)
    {
        var exists = await _db.Documents.AnyAsync(d => d.Id == id);
        if (!exists)
        {
            return NotFound();
        }

        var versions = await _db.DocumentVersions
            .Where(v => v.DocumentId == id)
            .Include(v => v.UploadedBy)
            .OrderByDescending(v => v.VersionNumber)
            .ToListAsync();

        return Ok(versions.Select(ToVersionDto));
    }

    [HttpPost("upload")]
    [Authorize(Roles = AppRoles.ProjectManagers)]
    [RequestSizeLimit(MaxFileSizeBytes)]
    public async Task<ActionResult<DocumentDto>> Upload(
        [FromForm] Guid projectId,
        [FromForm] DocumentType type,
        [FromForm] string? name,
        IFormFile file)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "A non-empty file is required." });
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return BadRequest(new { message = $"Unsupported file type. Allowed: {string.Join(", ", AllowedExtensions)}." });
        }

        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == projectId);
        if (project is null)
        {
            return BadRequest(new { message = "Project not found." });
        }

        var documentName = string.IsNullOrWhiteSpace(name)
            ? Path.GetFileNameWithoutExtension(file.FileName)
            : name.Trim();

        var document = await _db.Documents
            .Include(d => d.Versions)
            .FirstOrDefaultAsync(d => d.ProjectId == projectId && d.Name == documentName);

        var isNewDocument = document is null;
        if (document is null)
        {
            document = new Document
            {
                Id = Guid.NewGuid(),
                ProjectId = projectId,
                Name = documentName,
                Type = type,
                Status = DocumentStatus.Uploaded,
                CreatedAt = DateTime.UtcNow
            };
            _db.Documents.Add(document);
        }

        var versionNumber = document.Versions.Count == 0
            ? 1
            : document.Versions.Max(v => v.VersionNumber) + 1;

        var versionId = Guid.NewGuid();
        var storedFileName = $"{versionId}{extension}";
        var storageDir = GetStorageDirectory();
        Directory.CreateDirectory(storageDir);
        var fullPath = Path.Combine(storageDir, storedFileName);

        await using (var fileStream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(fileStream);
        }

        string? extractedText = null;
        var pageCount = 0;
        var status = DocumentStatus.Processed;

        try
        {
            await using var readStream = System.IO.File.OpenRead(fullPath);
            var result = await _extractor.ExtractAsync(readStream, file.FileName, file.ContentType);
            extractedText = result.Text;
            pageCount = result.PageCount;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Text extraction failed for {FileName}", file.FileName);
            status = DocumentStatus.Failed;
        }

        var version = new DocumentVersion
        {
            Id = versionId,
            DocumentId = document.Id,
            VersionNumber = versionNumber,
            FileName = file.FileName,
            StoredFileName = storedFileName,
            ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
            SizeBytes = file.Length,
            PageCount = pageCount,
            ExtractedText = extractedText,
            UploadedById = userId.Value,
            UploadedAt = DateTime.UtcNow
        };

        _db.DocumentVersions.Add(version);
        document.Status = status;
        if (!isNewDocument)
        {
            document.Type = type;
        }

        await _db.SaveChangesAsync();

        var saved = await _db.Documents
            .Include(d => d.Project)
            .Include(d => d.Versions)
                .ThenInclude(v => v.UploadedBy)
            .FirstAsync(d => d.Id == document.Id);

        return Ok(ToDto(saved));
    }

    [HttpGet("versions/{versionId:guid}/download")]
    public async Task<IActionResult> Download(Guid versionId)
    {
        var version = await _db.DocumentVersions.FirstOrDefaultAsync(v => v.Id == versionId);
        if (version is null)
        {
            return NotFound();
        }

        var fullPath = Path.Combine(GetStorageDirectory(), version.StoredFileName);
        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound(new { message = "File is missing from storage." });
        }

        var bytes = await System.IO.File.ReadAllBytesAsync(fullPath);
        return File(bytes, version.ContentType, version.FileName);
    }

    [HttpGet("versions/{versionId:guid}/preview")]
    public async Task<ActionResult<DocumentPreviewDto>> Preview(Guid versionId)
    {
        var version = await _db.DocumentVersions
            .Include(v => v.Document)
            .FirstOrDefaultAsync(v => v.Id == versionId);

        if (version is null || version.Document is null)
        {
            return NotFound();
        }

        return Ok(new DocumentPreviewDto(
            version.DocumentId,
            version.Document.Name,
            version.VersionNumber,
            version.PageCount,
            version.Document.Status,
            version.ExtractedText ?? string.Empty));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.ProjectManagers)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var document = await _db.Documents
            .Include(d => d.Versions)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (document is null)
        {
            return NotFound();
        }

        var storageDir = GetStorageDirectory();
        foreach (var version in document.Versions)
        {
            var fullPath = Path.Combine(storageDir, version.StoredFileName);
            if (System.IO.File.Exists(fullPath))
            {
                try
                {
                    System.IO.File.Delete(fullPath);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to delete stored file {File}", version.StoredFileName);
                }
            }
        }

        _db.Documents.Remove(document);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private string GetStorageDirectory()
    {
        var configured = _config["Storage:DocumentsPath"];
        return string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(_env.ContentRootPath, "uploads")
            : configured;
    }

    private Guid? GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    private static DocumentDto ToDto(Document d)
    {
        var latest = d.Versions.OrderByDescending(v => v.VersionNumber).FirstOrDefault();
        return new DocumentDto(
            d.Id,
            d.ProjectId,
            d.Project?.Name ?? string.Empty,
            d.Name,
            d.Type,
            d.Status,
            d.CreatedAt,
            latest?.VersionNumber ?? 0,
            latest?.Id,
            d.Versions.Count,
            latest?.UploadedBy?.FullName ?? string.Empty,
            latest?.UploadedAt ?? d.CreatedAt);
    }

    private static DocumentVersionDto ToVersionDto(DocumentVersion v) => new(
        v.Id,
        v.VersionNumber,
        v.FileName,
        v.ContentType,
        v.SizeBytes,
        v.PageCount,
        v.UploadedById,
        v.UploadedBy?.FullName ?? string.Empty,
        v.UploadedAt);
}
