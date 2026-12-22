using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QestByQest.Domain.Entities;

namespace QestByQest.Infrastructure.Persistence.Configurations;

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder) =>
        builder.Property(x => x.FullName).HasMaxLength(100).IsRequired();
}

public class CommitmentConfiguration : IEntityTypeConfiguration<Commitment>
{
    public void Configure(EntityTypeBuilder<Commitment> builder)
    {
        // Ids are assigned in code, so EF must not treat a set key as an existing row.
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Provider).HasMaxLength(80);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.MonthlyAmount).HasPrecision(18, 2);
        builder.Property(x => x.OriginalTotalPrice).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.UserId, x.IsDeleted });
        builder.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.CommitmentId, x.Period }).IsUnique();
        builder.HasOne(x => x.Commitment).WithMany(x => x.Payments)
            .HasForeignKey(x => x.CommitmentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasQueryFilter(x => !x.Commitment!.IsDeleted);
    }
}

public class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
{
    public void Configure(EntityTypeBuilder<UserSettings> builder)
    {
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Language).HasMaxLength(5).IsRequired();
        builder.Property(x => x.Theme).HasConversion<string>().HasMaxLength(10);
        builder.Property(x => x.AccentColor).HasMaxLength(7).IsRequired();
        builder.Property(x => x.MonthlyIncome).HasPrecision(18, 2);
        builder.HasIndex(x => x.UserId).IsUnique();
        builder.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ReplacedByHash).HasMaxLength(64);
        // A concurrent second use of the same token must fail instead of minting two successors.
        builder.Property(x => x.RevokedAtUtc).IsConcurrencyToken();
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.UserId);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
