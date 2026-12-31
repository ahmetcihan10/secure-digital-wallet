using DigitalWallet.Domain.Entities;
using DigitalWallet.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalWallet.Infrastructure.Persistence.Configurations;

internal sealed class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.ToTable("wallets", t => t.HasCheckConstraint(
            "ck_wallets_balance_non_negative",
            "is_system_wallet = true OR balance >= 0"));

        builder.HasKey(w => w.Id).HasName("pk_wallets");
        builder.Ignore(w => w.DomainEvents);

        builder.Property(w => w.Id)
            .HasColumnName("id")
            .HasColumnType(ColumnTypes.Uuid)
            .ValueGeneratedNever();

        builder.Property(w => w.UserId)
            .HasColumnName("user_id")
            .HasColumnType(ColumnTypes.Uuid)
            .IsRequired();

        builder.Property(w => w.WalletNumber)
            .HasColumnName("wallet_number")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(w => w.Currency)
            .HasColumnName("currency_code")
            .HasConversion(new CurrencyConverter())
            .HasMaxLength(ColumnTypes.CurrencyCodeLength)
            .IsRequired();

        builder.Property(w => w.Balance)
            .HasColumnName("balance")
            .HasColumnType(ColumnTypes.Money)
            .IsRequired();

        builder.Property(w => w.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(ColumnTypes.EnumMaxLength)
            .IsRequired();

        builder.Property(w => w.IsSystemWallet)
            .HasColumnName("is_system_wallet")
            .HasDefaultValue(false)
            .IsRequired();

        // PostgreSQL xmin sistem kolonu → optimistic concurrency token.
        builder.Property(w => w.RowVersion)
            .IsRowVersion();

        builder.Property(w => w.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType(ColumnTypes.TimestampTz)
            .IsRequired();

        builder.Property(w => w.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType(ColumnTypes.TimestampTz);

        builder.HasIndex(w => w.WalletNumber)
            .IsUnique()
            .HasDatabaseName("ux_wallets_wallet_number");

        builder.HasIndex(w => w.UserId)
            .HasDatabaseName("ix_wallets_user_id");

        builder.HasOne<User>()
            .WithMany(u => u.Wallets)
            .HasForeignKey(w => w.UserId)
            .HasConstraintName("fk_wallets_users_user_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
