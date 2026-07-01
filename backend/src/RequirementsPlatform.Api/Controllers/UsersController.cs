using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RequirementsPlatform.Api.Domain.Constants;
using RequirementsPlatform.Api.Domain.Entities;
using RequirementsPlatform.Api.Dtos;

namespace RequirementsPlatform.Api.Controllers;

/// <summary>
/// Administrator-only user management: list, create, update, delete, assign roles (Module 1).
/// </summary>
[ApiController]
[Authorize(Roles = AppRoles.Administrator)]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    [HttpGet("roles")]
    public ActionResult<IEnumerable<string>> GetRoles() => Ok(AppRoles.All);

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserListItemDto>>> GetUsers()
    {
        var users = _userManager.Users.OrderBy(u => u.UserName).ToList();
        var result = new List<UserListItemDto>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(ToDto(user, roles));
        }

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserListItemDto>> GetUser(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return NotFound();
        }

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(ToDto(user, roles));
    }

    [HttpPost]
    public async Task<ActionResult<UserListItemDto>> CreateUser(CreateUserRequest request)
    {
        if (!AppRoles.All.Contains(request.Role))
        {
            return BadRequest(new { message = $"Invalid role '{request.Role}'." });
        }

        if (await _userManager.FindByNameAsync(request.UserName) is not null)
        {
            return Conflict(new { message = "Username is already taken." });
        }

        if (await _userManager.FindByEmailAsync(request.Email) is not null)
        {
            return Conflict(new { message = "Email address is already in use." });
        }

        var user = new ApplicationUser
        {
            UserName = request.UserName,
            Email = request.Email,
            FullName = request.FullName,
            EmailConfirmed = true,
            IsActive = true
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
        }

        await _userManager.AddToRoleAsync(user, request.Role);

        var roles = await _userManager.GetRolesAsync(user);
        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, ToDto(user, roles));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserListItemDto>> UpdateUser(Guid id, UpdateUserRequest request)
    {
        if (!AppRoles.All.Contains(request.Role))
        {
            return BadRequest(new { message = $"Invalid role '{request.Role}'." });
        }

        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return NotFound();
        }

        if (!string.Equals(user.Email, request.Email, StringComparison.OrdinalIgnoreCase))
        {
            var existing = await _userManager.FindByEmailAsync(request.Email);
            if (existing is not null && existing.Id != user.Id)
            {
                return Conflict(new { message = "Email address is already in use." });
            }
            user.Email = request.Email;
        }

        user.FullName = request.FullName;
        user.IsActive = request.IsActive;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return BadRequest(new { errors = updateResult.Errors.Select(e => e.Description) });
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (!currentRoles.Contains(request.Role))
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, request.Role);
        }

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(ToDto(user, roles));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return NotFound();
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (currentUserId == user.Id.ToString())
        {
            return BadRequest(new { message = "You cannot delete your own account." });
        }

        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
        }

        return NoContent();
    }

    private static UserListItemDto ToDto(ApplicationUser user, IList<string> roles) => new(
        user.Id,
        user.UserName!,
        user.FullName,
        user.Email!,
        roles,
        user.IsActive,
        user.CreatedAt);
}
