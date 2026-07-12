using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SupportPlatform.Domain.Constants;
using SupportPlatform.Domain.Entities;
using SupportPlatform.Domain.Enums;
using SupportPlatform.Persistence.Configurations;

namespace SupportPlatform.Persistence.Seeding;

public static class DbSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ILogger? logger = null,
        CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync(roleManager, logger, cancellationToken);
        await SeedAdminUserAsync(userManager, logger, cancellationToken);
    }

    private static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager,
        ILogger? logger,
        CancellationToken cancellationToken)
    {
        if (!await roleManager.RoleExistsAsync(Roles.Admin))
        {
            await roleManager.CreateAsync(new IdentityRole(Roles.Admin));
            logger?.LogInformation("Seeded role: {Role}", Roles.Admin);
        }

        if (!await roleManager.RoleExistsAsync(Roles.User))
        {
            await roleManager.CreateAsync(new IdentityRole(Roles.User));
            logger?.LogInformation("Seeded role: {Role}", Roles.User);
        }
    }

    private static async Task SeedAdminUserAsync(
        UserManager<ApplicationUser> userManager,
        ILogger? logger,
        CancellationToken cancellationToken)
    {
        var adminUser = await userManager.FindByEmailAsync(DefaultUser.AdminEmail);

        if (adminUser is not null)
        {
            if (!await userManager.IsInRoleAsync(adminUser, Roles.Admin))
            {
                await userManager.AddToRoleAsync(adminUser, Roles.Admin);
                logger?.LogInformation("Assigned {Role} role to existing admin user.", Roles.Admin);
            }

            return;
        }

        adminUser = new ApplicationUser
        {
            Id = SeedData.AdminUserId,
            UserName = DefaultUser.AdminUserName,
            Email = DefaultUser.AdminEmail,
            EmailConfirmed = true,
            FullName = DefaultUser.AdminFullName,
            AccountStatus = AccountStatus.Active,
            RegistrationDate = DateTime.UtcNow
        };

        var hasher = new PasswordHasher<ApplicationUser>();
        adminUser.PasswordHash = hasher.HashPassword(adminUser, DefaultUser.AdminPassword);

        var createResult = await userManager.CreateAsync(adminUser, DefaultUser.AdminPassword);

        if (createResult.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, Roles.Admin);
            logger?.LogInformation("Seeded default admin user: {Email}", DefaultUser.AdminEmail);
        }
        else
        {
            var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to seed admin user. Errors: {errors}");
        }
    }
}
