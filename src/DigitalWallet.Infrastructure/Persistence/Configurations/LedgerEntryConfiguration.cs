using DigitalWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalWallet.Infrastructure.Persistence.Configurations;

internal sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("ledger_entries");

        builder.HasKey(l => l.Id).HasName("pk_ledger_entries");

        builder.Property(l => l.Id)
            .HasColumnName("id")
            .HasColumnType(ColumnTypes.Uuid)
            .ValueGeneratedNever();

        builder.Property(l => l.TransactionId)
            .HasColumnName("transaction_id")
            .HasColumnType(ColumnTypes.Uuid)
            .IsRequired();

        builder.Property(l => l.WalletId)
            .HasColumnName("wallet_id")
            .HasColumnType(ColumnTypes.Uuid)
            .IsRequired();

        builder.Property(l => l.EntryType)
            .HasColumnName("entry_type")
            .HasConversion<string>()
            .HasMaxLength(ColumnTypes.EnumMaxLength)
            .IsRequired();

        builder.Property(l => l.Amount)
            .HasColumnName("amount")
            .HasColumnType(ColumnTypes.Money)
            .IsRequired();

        builder.Property(l => l.BalanceAfter)
            .HasColumnName("balance_after")
            .HasColumnType(ColumnTypes.Money)
            .IsRequired();

        builder.Property(l => l.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType(ColumnTypes.TimestampTz)
            .IsRequired();

        builder.HasIndex(l => new { l.WalletId, l.CreatedAt })
            .HasDatabaseName("ix_ledger_entries_wallet_id_created_at");

        builder.HasIndex(l => l.TransactionId)
            .HasDatabaseName("ix_ledger_entries_transaction_id");

        builder.HasOne<Transaction>()
            .WithMany(t => t.LedgerEntries)
            .HasForeignKey(l => l.TransactionId)
            .HasConstraintName("fk_ledger_entries_transactions_transaction_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Wallet>()
            .WithMany()
            .HasForeignKey(l => l.WalletId)
            .HasConstraintName("fk_ledger_entries_wallets_wallet_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
