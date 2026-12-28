using Methi.Messaging.Contracts;
using Methi.Services.Identity.Accounts;
using Methi.Services.Identity.Codes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Methi.Services.Identity.Data;

public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.Property(account => account.Id).ValueGeneratedNever();
        builder.Property(account => account.Email).IsEmail();
        builder.HasIndex(account => account.Email).IsUnique();
        builder.Property(account => account.Name).HasMaxLength(Account.NameMaxLength);
        builder.Property(account => account.TermsVersion).HasMaxLength(Account.TermsVersionMaxLength);
        builder.HasMany(account => account.Roles).WithOne().HasForeignKey(role => role.AccountId);
    }
}

public class AccountRoleConfiguration : IEntityTypeConfiguration<AccountRole>
{
    public void Configure(EntityTypeBuilder<AccountRole> builder)
    {
        builder.ToTable("AccountRoles");
        builder.HasKey(role => new { role.AccountId, role.Role });
        builder.Property(role => role.Role).HasMaxLength(Role.MaxLength);
    }
}

public class RoleChangeConfiguration : IEntityTypeConfiguration<RoleChange>
{
    public void Configure(EntityTypeBuilder<RoleChange> builder)
    {
        builder.Property(change => change.Role).HasMaxLength(Role.MaxLength);
        builder.HasIndex(change => change.AccountId);
    }
}

public class AttemptConfiguration : IEntityTypeConfiguration<Attempt>
{
    public void Configure(EntityTypeBuilder<Attempt> builder)
    {
        builder.Property(attempt => attempt.Id).ValueGeneratedNever();
        builder.Property(attempt => attempt.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(attempt => attempt.Email).IsEmail();
        builder.Property(attempt => attempt.Name).HasMaxLength(Account.NameMaxLength);
        builder.Property(attempt => attempt.TermsVersion).HasMaxLength(Account.TermsVersionMaxLength);
        builder.Property(attempt => attempt.CodeHash).HasMaxLength(32).IsFixedLength();
        builder.Property(attempt => attempt.RowVersion).IsRowVersion();
    }
}

public class SentEmailConfiguration : IEntityTypeConfiguration<SentEmail>
{
    public void Configure(EntityTypeBuilder<SentEmail> builder)
    {
        builder.Property(sent => sent.Email).IsEmail();
        builder.HasIndex(sent => new { sent.Email, sent.SentAt });
    }
}

internal static class EmailColumn
{
    // Compared byte by byte. The default would treat some different characters as equal.
    public static void IsEmail(this PropertyBuilder<string> property) =>
        property.HasMaxLength(EmailRule.MaxLength).UseCollation("Latin1_General_BIN2");
}
