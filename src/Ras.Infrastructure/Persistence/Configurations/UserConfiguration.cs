using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ras.Domain.Tenants;
using Ras.Domain.Users;

namespace Ras.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).ValueGeneratedNever();

        builder.Property(user => user.Email).HasMaxLength(320).IsRequired();
        builder.HasIndex(user => user.Email).IsUnique();

        builder.Property(user => user.PasswordHash).IsRequired();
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

        // AppRoleIds is computed from the private _appRoles field, which EF maps instead.
        builder.Ignore(user => user.AppRoleIds);
        builder.HasMany<UserAppRole>("_appRoles").WithOne().HasForeignKey(userAppRole => userAppRole.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation("_appRoles").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
