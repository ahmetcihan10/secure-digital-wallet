using DigitalWallet.Domain.Entities;
using DigitalWallet.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalWallet.Infrastructure.Persistence.Configurations;

internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("transactions");

        builder.HasKey(t => t.Id).HasName("pk_transactions");
        builder.Ignore(t => t.DomainEvents);

        builder.Property(t => t.Id)
            .HasColumnName("id")
            .HasColumnType(ColumnTypes.Uuid)
            .ValueGeneratedNever();

        builder.Property(t => t.IdempotencyKey)
            .HasColumnName("idempotency_key")
            .HasColumnType(ColumnTypes.Uuid)
            .IsRequired();

        builder.Property(t => t.SourceWalletId)
            .HasColumnName("source_wallet_id")
            .HasColumnType(ColumnTypes.Uuid);

        builder.Property(t => t.TargetWalletId)
            .HasColumnName("target_wallet_id")
            .HasColumnType(ColumnTypes.Uuid);

        builder.Property(t => t.Amount)
            .HasColumnName("amount")
            .HasColumnType(ColumnTypes.Money)
            .IsRequired();

        builder.Property(t => t.Currency)
            .HasColumnName("currency_code")
            .HasConversion(new CurrencyConverter())
            .HasMaxLength(ColumnTypes.CurrencyCodeLength)
            .IsRequired();

        builder.Property(t => t.Type)
            .HasColumnName("type")
            .HasConversion<string>()
            .HasMaxLength(ColumnTypes.EnumMaxLength)
            .IsRequired();

        builder.Property(t => t.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(ColumnTypes.EnumMaxLength)
            .IsRequired();

        builder.Property(t => t.Description)
            .HasColumnName("description")
            .HasMaxLength(500);

        builder.Property(t => t.FraudScore)
            .HasColumnName("fraud_score")
            .HasColumnType(ColumnTypes.Score);

        builder.Property(t => t.CorrelationId)
            .HasColumnName("correlation_id")
            .HasMaxLength(ColumnTypes.CorrelationIdMaxLength)
            .IsRequired();

        builder.Property(t => t.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType(ColumnTypes.TimestampTz)
            .IsRequired();

        builder.Property(t => t.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType(ColumnTypes.TimestampTz);

        builder.HasIndex(t => t.IdempotencyKey)
            .IsUnique()
            .HasDatabaseName("ux_transactions_idempotency_key");

        builder.HasIndex(t => t.CorrelationId)
            .HasDatabaseName("ix_transactions_correlation_id");

        builder.HasIndex(t => t.SourceWalletId)
            .HasDatabaseName("ix_transactions_source_wallet_id");

        builder.HasIndex(t => t.TargetWalletId)
            .HasDatabaseName("ix_transactions_target_wallet_id");

        builder.HasOne<Wallet>()
            .WithMany()
            .HasForeignKey(t => t.SourceWalletId)
            .HasConstraintName("fk_transactions_wallets_source_wallet_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Wallet>()
            .WithMany()
            .HasForeignKey(t => t.TargetWalletId)
            .HasConstraintName("fk_transactions_wallets_target_wallet_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(t => t.LedgerEntries)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
