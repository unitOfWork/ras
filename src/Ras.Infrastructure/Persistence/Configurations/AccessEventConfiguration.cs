using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ras.Domain.Doors.Models;
using Ras.Domain.Events.Models;
using Ras.Domain.Tenants.Models;
using Ras.Domain.Users.Models;

namespace Ras.Infrastructure.Persistence.Configurations;

internal sealed class AccessEventConfiguration : IEntityTypeConfiguration<AccessEvent>
{
    public void Configure(EntityTypeBuilder<AccessEvent> builder)
    {
        builder.ToTable("events");

        // occurred_at is part of the key because the table is range-partitioned on it,
        // and PostgreSQL requires the partition column in every unique constraint.
        builder.HasKey(accessEvent => new { accessEvent.Id, accessEvent.OccurredAt });
        builder.Property(accessEvent => accessEvent.Id).ValueGeneratedNever();

        builder.Property(accessEvent => accessEvent.Outcome).HasConversion<string>().HasMaxLength(32);
        builder.Property(accessEvent => accessEvent.OccurredAt).HasColumnType("timestamptz");

        // Main history query: newest events of a tenant.
        builder.HasIndex(accessEvent => new { accessEvent.TenantId, accessEvent.OccurredAt });

        builder.HasOne<Tenant>().WithMany().HasForeignKey(accessEvent => accessEvent.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Door>().WithMany().HasForeignKey(accessEvent => accessEvent.DoorId).OnDelete(DeleteBehavior.Restrict);

        // Added constraint name because User has no DbSet
        builder.HasOne<User>().WithMany().HasForeignKey(accessEvent => accessEvent.UserId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_events_users_user_id");
    }
}
