using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RequirementsPlatform.Api.Data;
using RequirementsPlatform.Api.Domain.Constants;
using RequirementsPlatform.Api.Domain.Entities;
using RequirementsPlatform.Api.Dtos;

namespace RequirementsPlatform.Api.Controllers;

/// <summary>
/// Project management: create, update, delete, archive, view (Module 2).
/// </summary>
[ApiController]
[Authorize]
[Route("api/projects")]
public class ProjectsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProjectsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProjectDto>>> GetProjects([FromQuery] bool includeArchived = false)
    {
        var query = _db.Projects.Include(p => p.CreatedBy).AsNoTracking().AsQueryable();
        if (!includeArchived)
        {
            query = query.Where(p => !p.IsArchived);
        }

        var projects = await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return Ok(projects.Select(ToDto));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProjectDto>> GetProject(Guid id)
    {
        var project = await _db.Projects
            .Include(p => p.CreatedBy)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        return project is null ? NotFound() : Ok(ToDto(project));
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.ProjectManagers)]
    public async Task<ActionResult<ProjectDto>> CreateProject(CreateProjectRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description ?? string.Empty,
            Customer = request.Customer ?? string.Empty,
            Domain = request.Domain ?? string.Empty,
            TechnologyStack = request.TechnologyStack ?? string.Empty,
            Status = request.Status,
            CreatedById = userId.Value,
            CreatedAt = DateTime.UtcNow
        };

        _db.Projects.Add(project);
        await _db.SaveChangesAsync();

        var created = await _db.Projects.Include(p => p.CreatedBy).AsNoTracking()
            .FirstAsync(p => p.Id == project.Id);

        return CreatedAtAction(nameof(GetProject), new { id = project.Id }, ToDto(created));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.ProjectManagers)]
    public async Task<ActionResult<ProjectDto>> UpdateProject(Guid id, UpdateProjectRequest request)
    {
        var project = await _db.Projects.Include(p => p.CreatedBy).FirstOrDefaultAsync(p => p.Id == id);
        if (project is null)
        {
            return NotFound();
        }

        project.Name = request.Name;
        project.Description = request.Description ?? string.Empty;
        project.Customer = request.Customer ?? string.Empty;
        project.Domain = request.Domain ?? string.Empty;
        project.TechnologyStack = request.TechnologyStack ?? string.Empty;
        project.Status = request.Status;
        project.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(ToDto(project));
    }

    [HttpPost("{id:guid}/archive")]
    [Authorize(Roles = AppRoles.ProjectManagers)]
    public async Task<ActionResult<ProjectDto>> ArchiveProject(Guid id)
    {
        return await SetArchived(id, true);
    }

    [HttpPost("{id:guid}/unarchive")]
    [Authorize(Roles = AppRoles.ProjectManagers)]
    public async Task<ActionResult<ProjectDto>> UnarchiveProject(Guid id)
    {
        return await SetArchived(id, false);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> DeleteProject(Guid id)
    {
        var project = await _db.Projects.FindAsync(id);
        if (project is null)
        {
            return NotFound();
        }

        _db.Projects.Remove(project);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<ActionResult<ProjectDto>> SetArchived(Guid id, bool archived)
    {
        var project = await _db.Projects.Include(p => p.CreatedBy).FirstOrDefaultAsync(p => p.Id == id);
        if (project is null)
        {
            return NotFound();
        }

        project.IsArchived = archived;
        project.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(ToDto(project));
    }

    private Guid? GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    private static ProjectDto ToDto(Project p) => new(
        p.Id,
        p.Name,
        p.Description,
        p.Customer,
        p.Domain,
        p.TechnologyStack,
        p.Status,
        p.IsArchived,
        p.CreatedById,
        p.CreatedBy?.FullName ?? string.Empty,
        p.CreatedAt,
        p.UpdatedAt);
}
