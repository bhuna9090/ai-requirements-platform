using Microsoft.AspNetCore.Identity;
using RequirementsPlatform.Api.Domain.Constants;
using RequirementsPlatform.Api.Domain.Entities;

namespace RequirementsPlatform.Api.Data;

/// <summary>
/// Seeds the six application roles and a default administrator account.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }

        var adminUserName = configuration["Seed:AdminUserName"] ?? "admin";
        var adminEmail = configuration["Seed:AdminEmail"] ?? "admin@requirements.local";
        var adminPassword = configuration["Seed:AdminPassword"] ?? "Admin@123";

        if (await userManager.FindByNameAsync(adminUserName) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminUserName,
                Email = adminEmail,
                FullName = "System Administrator",
                EmailConfirmed = true,
                IsActive = true
            };

            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, AppRoles.Administrator);
            }
        }
    }
}
