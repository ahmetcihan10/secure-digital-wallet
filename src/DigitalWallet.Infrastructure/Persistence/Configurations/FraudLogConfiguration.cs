using DigitalWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalWallet.Infrastructure.Persistence.Configurations;

internal sealed class FraudLogConfiguration : IEntityTypeConfiguration<FraudLog>
{
    public void Configure(EntityTypeBuilder<FraudLog> builder)
    {
        builder.ToTable("fraud_logs");

        builder.HasKey(f => f.Id).HasName("pk_fraud_logs");

        builder.Property(f => f.Id)
            .HasColumnName("id")
            .HasColumnType(ColumnTypes.Uuid)
            .ValueGeneratedNever();

        builder.Property(f => f.TransactionId)
            .HasColumnName("transaction_id")
            .HasColumnType(ColumnTypes.Uuid)
            .IsRequired();

        builder.Property(f => f.RiskScore)
            .HasColumnName("risk_score")
            .HasColumnType(ColumnTypes.Score)
            .IsRequired();

        builder.Property(f => f.Decision)
            .HasColumnName("decision")
            .HasConversion<string>()
            .HasMaxLength(ColumnTypes.EnumMaxLength)
            .IsRequired();

        builder.Property(f => f.ModelVersion)
            .HasColumnName("model_version")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(f => f.FeaturesSnapshot)
            .HasColumnName("features_snapshot")
            .HasColumnType(ColumnTypes.Jsonb)
            .IsRequired();

        builder.Property(f => f.IsFallback)
            .HasColumnName("is_fallback")
            .IsRequired();

        builder.Property(f => f.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType(ColumnTypes.TimestampTz)
            .IsRequired();

        builder.HasIndex(f => f.TransactionId)
            .HasDatabaseName("ix_fraud_logs_transaction_id");

        builder.HasOne<Transaction>()
            .WithMany()
            .HasForeignKey(f => f.TransactionId)
            .HasConstraintName("fk_fraud_logs_transactions_transaction_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
