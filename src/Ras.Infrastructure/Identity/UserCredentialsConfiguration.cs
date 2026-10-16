using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ras.Domain.Users.Models;

namespace Ras.Infrastructure.Identity;

/// <summary>
/// Overrides the AspNet* names that IdentityUserContext gives its tables, so the Identity user store follows the snake_case schema.
/// Applied after base.OnModelCreating, so these settings win.
/// </summary>
internal sealed class UserCredentialsConfiguration :
    IEntityTypeConfiguration<UserCredentials>,
    IEntityTypeConfiguration<IdentityUserClaim<Guid>>,
    IEntityTypeConfiguration<IdentityUserLogin<Guid>>,
    IEntityTypeConfiguration<IdentityUserToken<Guid>>
{
    public void Configure(EntityTypeBuilder<UserCredentials> builder)
    {
        builder.ToTable("user_credentials");

        // The Id is the domain User's Id, never generated.
        builder.Property(credentials => credentials.Id).ValueGeneratedNever();
        builder.HasOne<User>().WithOne().HasForeignKey<UserCredentials>(credentials => credentials.Id).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_user_credentials_users_id");

        // Identity only checks email uniqueness in code (RequireUniqueEmail), so the database enforces it too.
        builder.HasIndex(credentials => credentials.NormalizedEmail).IsUnique().HasDatabaseName("ix_user_credentials_normalized_email");
        builder.HasIndex(credentials => credentials.NormalizedUserName).HasDatabaseName("ix_user_credentials_normalized_user_name");
    }

    public void Configure(EntityTypeBuilder<IdentityUserClaim<Guid>> builder) => builder.ToTable("user_credential_claims");

    public void Configure(EntityTypeBuilder<IdentityUserLogin<Guid>> builder) => builder.ToTable("user_credential_logins");

    public void Configure(EntityTypeBuilder<IdentityUserToken<Guid>> builder) => builder.ToTable("user_credential_tokens");
}
