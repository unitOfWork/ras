using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.Users.Models;

namespace Ras.Infrastructure.Persistence.Configurations;

internal sealed class UserAppRoleConfiguration : IEntityTypeConfiguration<UserAppRole>
{
    public void Configure(EntityTypeBuilder<UserAppRole> builder)
    {
        builder.ToTable("user_app_roles");

        builder.HasKey(userAppRole => new { userAppRole.UserId, userAppRole.AppRoleId });

        builder.HasOne<AppRole>().WithMany().HasForeignKey(userAppRole => userAppRole.AppRoleId).OnDelete(DeleteBehavior.Cascade);
    }
}
