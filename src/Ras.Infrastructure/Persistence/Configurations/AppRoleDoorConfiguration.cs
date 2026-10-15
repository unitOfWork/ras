using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ras.Domain.AppRoles;
using Ras.Domain.Doors;

namespace Ras.Infrastructure.Persistence.Configurations;

internal sealed class AppRoleDoorConfiguration : IEntityTypeConfiguration<AppRoleDoor>
{
    public void Configure(EntityTypeBuilder<AppRoleDoor> builder)
    {
        builder.ToTable("app_role_doors");

        builder.HasKey(appRoleDoor => new { appRoleDoor.AppRoleId, appRoleDoor.DoorId });

        // The FK to app_roles is configured from the AppRole side, through its _doors navigation.
        builder.HasOne<Door>().WithMany().HasForeignKey(appRoleDoor => appRoleDoor.DoorId).OnDelete(DeleteBehavior.Restrict);
    }
}
