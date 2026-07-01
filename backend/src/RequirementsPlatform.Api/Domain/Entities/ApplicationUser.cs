using Microsoft.AspNetCore.Identity;

namespace RequirementsPlatform.Api.Domain.Entities;

/// <summary>
/// Application user backed by ASP.NET Core Identity (Module 1).
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
