using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.Doors.Models;

namespace Ras.Infrastructure.Persistence.Configurations;

internal sealed class AppRoleDoorConfiguration : IEntityTypeConfiguration<AppRoleDoor>
{
    public void Configure(EntityTypeBuilder<AppRoleDoor> builder)
    {
        builder.ToTable("app_role_doors");

        builder.HasKey(appRoleDoor => new { appRoleDoor.AppRoleId, appRoleDoor.DoorId });

        builder.HasOne<Door>().WithMany().HasForeignKey(appRoleDoor => appRoleDoor.DoorId).OnDelete(DeleteBehavior.Restrict);
    }
}
