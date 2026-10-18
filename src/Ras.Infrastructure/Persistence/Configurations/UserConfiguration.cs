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
        builder.Property<uint>("Version").HasColumnName("xmin").IsRowVersion();
        builder.Ignore(user => user.AppRoleIds);

        builder.HasIndex(user => user.TenantId);

        builder.HasOne<Tenant>().WithMany().HasForeignKey(user => user.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(user => user.AppRoles).WithOne().HasForeignKey(userAppRole => userAppRole.UserId).OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_user_app_roles_users_user_id");
        builder.Navigation(user => user.AppRoles).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
