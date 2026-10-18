using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ras.Domain.Doors.Models;
using Ras.Domain.Tenants.Models;

namespace Ras.Infrastructure.Persistence.Configurations;

internal sealed class DoorConfiguration : IEntityTypeConfiguration<Door>
{
    public void Configure(EntityTypeBuilder<Door> builder)
    {
        builder.ToTable("doors");

        builder.HasKey(door => door.Id);

        builder.Property(door => door.Id).ValueGeneratedNever();
        builder.Property(door => door.Name).HasMaxLength(200).IsRequired();
        builder.Property(door => door.LockId).HasMaxLength(100);
        builder.Property(door => door.DeletedAt).HasColumnType("timestamptz");
        builder.Property(door => door.CreatedAt).HasColumnType("timestamptz");
        builder.Property(door => door.UpdatedAt).HasColumnType("timestamptz");
        builder.Property<uint>("Version").HasColumnName("xmin").IsRowVersion();
        builder.Ignore(door => door.IsDeleted);

        builder.HasIndex(door => door.LockId).IsUnique();
        builder.HasIndex(door => door.TenantId);
        builder.HasIndex(door => new { door.TenantId, door.Name }).IsUnique().HasFilter("deleted_at IS NULL"); //name unique by tenant

        builder.HasOne<Tenant>().WithMany().HasForeignKey(door => door.TenantId).OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(door => door.DeletedAt == null); // Soft delete filter to ignore deleted doors in queries
    }
}
