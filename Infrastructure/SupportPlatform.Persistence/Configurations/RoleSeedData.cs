using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportPlatform.Domain.Constants;

namespace SupportPlatform.Persistence.Configurations;

public static class SeedData
{
    public const string AdminRoleId = "11111111-1111-1111-1111-111111111111";
    public const string UserRoleId = "22222222-2222-2222-2222-222222222222";
    public const string AdminUserId = "33333333-3333-3333-3333-333333333333";
}

public class RoleSeedData : IEntityTypeConfiguration<IdentityRole>
{
    public void Configure(EntityTypeBuilder<IdentityRole> builder)
    {
        builder.HasData(
            new IdentityRole
            {
                Id = SeedData.AdminRoleId,
                Name = Roles.Admin,
                NormalizedName = Roles.Admin.ToUpperInvariant()
            },
            new IdentityRole
            {
                Id = SeedData.UserRoleId,
                Name = Roles.User,
                NormalizedName = Roles.User.ToUpperInvariant()
            }
        );
    }
}
