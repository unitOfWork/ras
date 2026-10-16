using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.Tenants.Models;

namespace Ras.Infrastructure.Persistence.Configurations;

internal sealed class AppRoleConfiguration : IEntityTypeConfiguration<AppRole>
{
    public void Configure(EntityTypeBuilder<AppRole> builder)
    {
        builder.ToTable("app_roles");

        builder.HasKey(role => role.Id);
        builder.Property(role => role.Id).ValueGeneratedNever();

        builder.Property(role => role.Name).HasMaxLength(200).IsRequired();
        builder.Property(role => role.Description).HasMaxLength(500);
        builder.Property(role => role.CreatedAt).HasColumnType("timestamptz");

        builder.HasIndex(role => new { role.TenantId, role.Name }).IsUnique();
        builder.HasOne<Tenant>().WithMany().HasForeignKey(role => role.TenantId).OnDelete(DeleteBehavior.Restrict);

        builder.Property<uint>("Version").HasColumnName("xmin").IsRowVersion();

        // Doors is read-only; EF writes through its backing field _doors. DoorIds is computed from it.
        builder.Ignore(role => role.DoorIds);
        builder.HasMany(role => role.Doors).WithOne().HasForeignKey(appRoleDoor => appRoleDoor.AppRoleId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(role => role.Doors).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
