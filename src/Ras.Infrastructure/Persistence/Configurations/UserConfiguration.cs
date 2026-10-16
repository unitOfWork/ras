using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ras.Domain.Tenants.Models;
using Ras.Domain.Users.Models;

namespace Ras.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).ValueGeneratedNever();

        builder.Property(user => user.FirstName).HasMaxLength(200).IsRequired();
        builder.Property(user => user.LastName).HasMaxLength(200).IsRequired();
        builder.Property(user => user.SystemRole).HasConversion<string>().HasMaxLength(32);
        builder.Property(user => user.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(user => user.CreatedAt).HasColumnType("timestamptz");
        builder.Property(user => user.UpdatedAt).HasColumnType("timestamptz");

        builder.HasIndex(user => user.TenantId);
        builder.HasOne<Tenant>().WithMany().HasForeignKey(user => user.TenantId).OnDelete(DeleteBehavior.Restrict);

        // PostgreSQL's xmin system column changes on every row update, so it works as a free concurrency token.
        builder.Property<uint>("Version").HasColumnName("xmin").IsRowVersion();

        // AppRoles is read-only; EF writes through its backing field _appRoles. AppRoleIds is computed from it.
        builder.Ignore(user => user.AppRoleIds);
        // Name pinned: User has no DbSet, so the convention would derive fk_user_app_roles_user_user_id.
        builder.HasMany(user => user.AppRoles).WithOne().HasForeignKey(userAppRole => userAppRole.UserId).OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_user_app_roles_users_user_id");
        builder.Navigation(user => user.AppRoles).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
