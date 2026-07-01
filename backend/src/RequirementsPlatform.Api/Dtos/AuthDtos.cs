using System.ComponentModel.DataAnnotations;

namespace RequirementsPlatform.Api.Dtos;

// ---- Authentication ----

public record LoginRequest(
    [Required] string UserName,
    [Required] string Password);

public record AuthResponse(
    string Token,
    DateTime ExpiresAt,
    Guid UserId,
    string UserName,
    string FullName,
    string Email,
    IList<string> Roles);

// ---- Profile / Account ----

public record UpdateProfileRequest(
    [Required] string FullName,
    [Required, EmailAddress] string Email);

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, MinLength(8)] string NewPassword);

public record UserProfileDto(
    Guid Id,
    string UserName,
    string FullName,
    string Email,
    IList<string> Roles,
    bool IsActive,
    DateTime CreatedAt);

// ---- User Management (Admin) ----

public record CreateUserRequest(
    [Required] string UserName,
    [Required, EmailAddress] string Email,
    [Required] string FullName,
    [Required, MinLength(8)] string Password,
    [Required] string Role);

public record UpdateUserRequest(
    [Required] string FullName,
    [Required, EmailAddress] string Email,
    [Required] string Role,
    bool IsActive);

public record UserListItemDto(
    Guid Id,
    string UserName,
    string FullName,
    string Email,
    IList<string> Roles,
    bool IsActive,
    DateTime CreatedAt);
